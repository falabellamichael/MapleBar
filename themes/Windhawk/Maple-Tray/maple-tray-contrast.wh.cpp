// ==WindhawkMod==
// @id maple-tray-contrast
// @name Maple Tray Contrast (Adaptive Tray Contrast, app icons only)
// @description Match transparent black or white notification icons to Windows mode. Keep colored icons, badges, clock and other system colors.
// @version 0.3.16-maple.1
// @author StillDialing (upstream), Maple contributors (tray-only adaptation)
// @include explorer.exe
// @architecture x86-64
// @compilerOptions -lgdi32 -lole32 -loleaut32 -lruntimeobject -lshell32 -ladvapi32
// ==/WindhawkMod==

// SPDX-License-Identifier: GPL-3.0-only
// Taskbar host lookup follows the ABI documented in m417z's
// taskbar-tray-show-on-hover Windhawk mod (GPL-3.0).
// Modified 2026-12-28 from Adaptive Tray Contrast 0.3.16 (StillDialing).
// Original source https://github.com/ramensoftware/windhawk-mods/blob/main/mods/adaptive-tray-contrast.wh.cpp
// Reuses its Windhawk lifecycle, XAML tray discovery and alpha painting.
// Only samples the app's own image. No desktop sampling or clock changes.

#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windhawk_utils.h>
#include <shellapi.h>

#include <algorithm>
#include <array>
#include <atomic>
#include <cmath>
#include <cstdint>
#include <cwchar>
#include <cwctype>
#include <memory>
#include <mutex>
#include <string>
#include <string_view>
#include <utility>
#include <vector>

#undef GetCurrentTime
#include <winrt/Windows.Foundation.Collections.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Storage.Streams.h>
#include <winrt/Windows.UI.Input.h>
#include <winrt/Windows.UI.h>
#include <winrt/Windows.UI.Xaml.Controls.h>
#include <winrt/Windows.UI.Xaml.Input.h>
#include <winrt/Windows.UI.Xaml.Media.h>
#include <winrt/Windows.UI.Xaml.Media.Imaging.h>

namespace {

using namespace winrt::Windows::UI::Xaml;
using winrt::Windows::UI::Color;
using winrt::Windows::UI::Colors;
using winrt::Windows::Foundation::IInspectable;
namespace Imaging = winrt::Windows::UI::Xaml::Media::Imaging;
using winrt::Windows::Foundation::AsyncStatus;
using winrt::Windows::Foundation::IAsyncAction;
using winrt::Windows::Foundation::IAsyncOperation;
using winrt::Windows::Storage::Streams::IBuffer;

using GetHost = void*(WINAPI*)(void*, void**);
using ReleaseHost = void(WINAPI*)(void*);
using StartTaskbar = void(WINAPI*)(void*);
GetHost g_primaryHost;
GetHost g_secondaryHost;
ReleaseHost g_releaseHost;
StartTaskbar g_originalStart;
void* g_primarySite;
void* g_secondarySite;
void* g_frameHeight;
std::atomic<bool> g_unloading;
std::atomic<HWND> g_samplerWindow;
std::mutex g_samplerLifecycle;
HMODULE g_module;
UINT g_controlMessage;
constexpr UINT kPollMs = 120;
std::atomic<UINT> g_activePollMs{kPollMs};
constexpr UINT kIdlePollMs = 350;
constexpr UINT_PTR kSampleTimer = 1;
constexpr wchar_t kSamplerClass[] = L"Windhawk.MapleTrayContrast.Sampler";
UINT g_interval = kPollMs;

struct Glyph {
    winrt::weak_ref<FrameworkElement> element;
    Media::ImageSource imageSource{nullptr};
    Controls::Image imageOverlay{nullptr};
    Imaging::RenderTargetBitmap capture{nullptr};
    IAsyncAction render{nullptr};
    IAsyncOperation<IBuffer> readback{nullptr};
    Imaging::WriteableBitmap imageTint{nullptr};
    std::vector<uint8_t> imageAlpha;
    int nativeTint = -1;
    ULONGLONG nextImageCapture = 0;
    int paintedTint = -1;
    bool present = false;
};
struct Tray {
    HWND window{};
    winrt::weak_ref<FrameworkElement> root;
    std::vector<Glyph> glyphs;
    ULONGLONG nextDiscovery = 0;
};

// Accessed only on the primary taskbar's UI thread.
std::vector<Tray>& Trays() {
    [[clang::no_destroy]] static std::vector<Tray> trays;
    return trays;
}

bool IsSecondary(HWND window) {
    wchar_t name[40]{};
    return GetClassNameW(window, name, ARRAYSIZE(name)) &&
           wcscmp(name, L"Shell_SecondaryTrayWnd") == 0;
}

XamlRoot ReadRoot(HWND window) {
    const bool secondary = IsSecondary(window);
    const auto getHost = secondary ? g_secondaryHost : g_primaryHost;
    const auto site = secondary ? g_secondarySite : g_primarySite;
    if (!getHost || !site) {
        return nullptr;
    }

    size_t offset = 0;
#if defined(_M_X64)
    const auto* code = static_cast<const BYTE*>(g_frameHeight);
    if (code[0] == 0x48 && code[1] == 0x83 && code[2] == 0xEC &&
        code[4] == 0x48 && code[5] == 0x83 && code[6] == 0xC1 && code[7] <= 0x7F) {
        offset = code[7];
    }
#elif defined(_M_ARM64)
    // Match the FrameHeight prologue and its positive pre-indexed LDR offset.
    const auto* code = static_cast<const DWORD*>(g_frameHeight);
    if (code[0] == 0xD503237F && (code[1] & 0xFFC07FFF) == 0xA9807BFD &&
        code[2] == 0x910003FD && (code[3] & 0xFFF00FE0) == 0xF8400C00) {
        offset = (code[3] >> 12) & 0xFF;
    }
#else
#error Unsupported architecture
#endif
    if (offset == 0 || offset % sizeof(void*) != 0) {
        static bool logged = false;
        if (!logged) {
            Wh_Log(L"Unsupported TaskbarHost::FrameHeight layout. Skipping.");
            logged = true;
        }
        return nullptr;
    }

    HWND bandWindow = secondary
        ? FindWindowExW(window, nullptr, L"WorkerW", nullptr)
        : static_cast<HWND>(GetPropW(window, L"TaskbandHWND"));
    if (!bandWindow) {
        return nullptr;
    }
    auto band = reinterpret_cast<void**>(GetWindowLongPtrW(bandWindow, 0));
    if (!band) {
        return nullptr;
    }
    for (size_t slot = 0; slot < 20; ++slot) {
        void* candidate = nullptr;
        SIZE_T bytesRead = 0;
        if (!ReadProcessMemory(GetCurrentProcess(), band + slot, &candidate,
                               sizeof(candidate), &bytesRead)) {
            break;
        }
        if (candidate != site) {
            continue;
        }
        void* host[2]{};
        getHost(band + slot, host);
        XamlRoot root{nullptr};
        IUnknown* element = nullptr;
        if (host[0] &&
            ReadProcessMemory(GetCurrentProcess(),
                              static_cast<const BYTE*>(host[0]) + offset,
                              &element, sizeof(element), &bytesRead) &&
            element) {
            FrameworkElement xaml{nullptr};
            if (SUCCEEDED(element->QueryInterface(
                    winrt::guid_of<FrameworkElement>(), winrt::put_abi(xaml))) &&
                xaml) {
                root = xaml.XamlRoot();
            }
        }
        if (host[1]) {
            g_releaseHost(host[1]);
        }
        return root;
    }
    return nullptr;
}

FrameworkElement FindTray(DependencyObject const& node, int depth = 0) {
    if (!node || depth > 12) {
        return nullptr;
    }
    if (winrt::get_class_name(node) == L"SystemTray.SystemTrayFrame") {
        return node.try_as<FrameworkElement>();
    }
    const auto count = Media::VisualTreeHelper::GetChildrenCount(node);
    for (int i = 0; i < count; ++i) {
        auto found = FindTray(Media::VisualTreeHelper::GetChild(node, i), depth + 1);
        if (found) {
            return found;
        }
    }
    return nullptr;
}

void Restore(Glyph& glyph) {
    if (glyph.imageOverlay) {
        if (auto parent = glyph.imageOverlay.Parent().try_as<Controls::Grid>()) {
            uint32_t index = 0;
            if (parent.Children().IndexOf(glyph.imageOverlay, index)) {
                parent.Children().RemoveAt(index);
            }
        }
        glyph.imageOverlay = nullptr;
    }
    glyph.imageTint = nullptr;
    glyph.imageSource = nullptr;
    glyph.capture = nullptr;
    glyph.render = nullptr;
    glyph.readback = nullptr;
    glyph.imageAlpha.clear();
    glyph.nativeTint = -1;
    glyph.nextImageCapture = 0;
    glyph.paintedTint = -1;
}
void RestoreTray(Tray& tray) {
    for (auto& glyph : tray.glyphs) {
        Restore(glyph);
    }
    tray.glyphs.clear();
    tray.root = {};
}

// Only ordinary notification images can enter the tint path.
void Collect(Tray& tray, DependencyObject const& node, bool app = false, int depth = 0) {
    if (!node || depth > 32) return;
    if (auto element = node.try_as<FrameworkElement>()) {
        if (element.Visibility() != Visibility::Visible || element.Opacity() == 0 ||
            element.Name() == L"MapleTrayInk") return;
        const auto type = winrt::get_class_name(element);
        app |= type == L"SystemTray.NotifyIconView";
        if (auto image = element.try_as<Controls::Image>()) {
            if (!app || image.ActualWidth() < 1 || image.ActualHeight() < 1) return;
            for (auto& item : tray.glyphs) {
                if (item.element.get() == element) {
                    item.present = true;
                    return;
                }
            }
            Glyph item;
            item.element = winrt::make_weak(element);
            item.present = true;
            tray.glyphs.push_back(std::move(item));
            return;
        }
    }
    const int count = Media::VisualTreeHelper::GetChildrenCount(node);
    for (int i = 0; i < count; ++i)
        Collect(tray, Media::VisualTreeHelper::GetChild(node, i), app, depth+1);
}
// Input is premultiplied BGRA. A colored badge, solid tile, mixed mark,
// or empty frame always yields the original artwork.
int TrayInk(const uint8_t* pixels, std::vector<uint8_t>& alpha) {
    bool black = true, white = true, transparent = false, visible = false;
    for (size_t i = 0; i < alpha.size(); ++i) {
        const auto a = alpha[i] = pixels[4*i+3];
        transparent |= a < 16;
        if (a < 16) continue;
        visible = true;
        for (int c = 0; c < 3; ++c) {
            const auto value = pixels[4*i+c];
            black &= value <= a/16;
            white &= value >= a-a/16;
        }
    }
    return transparent && visible && black != white ? int(white) : -1;
}
void ReadInputImage(Glyph& glyph, Controls::Image const& image) {
    if (glyph.readback) {
        const auto status = glyph.readback.Status();
        if (status == AsyncStatus::Started) {
            return;
        }
        auto finished = std::exchange(glyph.readback, nullptr);
        if (status != AsyncStatus::Completed) {
            return;
        }
        auto buffer = finished.GetResults();
        const int width = glyph.capture.PixelWidth();
        const int height = glyph.capture.PixelHeight();
        if (!buffer || width < 1 || height < 1 || width > 128 || height > 128 ||
            buffer.Length() < static_cast<uint32_t>(width * height * 4)) {
            return;
        }
        const auto* pixels = buffer.data();
        std::vector<uint8_t> alpha(static_cast<size_t>(width) * height);
        const int native = TrayInk(pixels, alpha);
        if (native != glyph.nativeTint) glyph.paintedTint = -1;
        glyph.nativeTint = native;
        if (!glyph.imageTint || glyph.imageTint.PixelWidth() != width ||
            glyph.imageTint.PixelHeight() != height) {
            glyph.imageTint = Imaging::WriteableBitmap(width, height);
            if (glyph.imageOverlay) {
                glyph.imageOverlay.Source(glyph.imageTint);
            }
            glyph.paintedTint = -1;
        }
        if (glyph.imageAlpha != alpha) {
            glyph.imageAlpha = std::move(alpha);
            glyph.paintedTint = -1;
        }
        return;
    }
    if (glyph.render) {
        const auto status = glyph.render.Status();
        if (status == AsyncStatus::Started) {
            return;
        }
        glyph.render = nullptr;
        if (status == AsyncStatus::Completed) {
            glyph.readback = glyph.capture.GetPixelsAsync();
        }
        return;
    }
    const auto now = GetTickCount64();
    if (now >= glyph.nextImageCapture) {
        glyph.nextImageCapture = now + 750;
        if (!glyph.capture) {
            glyph.capture = Imaging::RenderTargetBitmap();
        }
        glyph.render = glyph.capture.RenderAsync(image);
    }
}

void PaintInputPixels(uint8_t* pixels, std::vector<uint8_t> const& alpha, bool white) {
    for (size_t i = 0; i < alpha.size(); ++i) {
        const uint8_t opacity = alpha[i];
        const uint8_t channel = white ? opacity : 0;
        pixels[4 * i] = channel;
        pixels[4 * i + 1] = channel;
        pixels[4 * i + 2] = channel;
        pixels[4 * i + 3] = opacity;
    }
}

void TintIcon(Glyph& glyph, Controls::Image const& image, int ink) {
    const auto source = image.Source();
    if (source != glyph.imageSource) {
        Restore(glyph);
        glyph.imageSource = source;
    }
    if (!source) return;
    ReadInputImage(glyph, image);
    if (glyph.nativeTint < 0 || glyph.nativeTint == ink) {
        if (glyph.imageOverlay && glyph.imageOverlay.Opacity() > 0) glyph.imageOverlay.Opacity(0.0);
        glyph.paintedTint = -1;
        return;
    }
    if (glyph.imageAlpha.empty() || glyph.paintedTint == ink) return;
    auto parent = image.Parent().try_as<Controls::Grid>();
    if (!parent) {
        return;
    }
    auto buffer = glyph.imageTint.PixelBuffer();
    PaintInputPixels(buffer.data(), glyph.imageAlpha, ink != 0);
    glyph.imageTint.Invalidate();
    if (!glyph.imageOverlay) {
        uint32_t index = 0;
        auto siblings = parent.Children();
        if (!siblings.IndexOf(image, index)) {
            return;
        }
        Controls::Image overlay;
        overlay.Name(L"MapleTrayInk");
        overlay.IsHitTestVisible(false);
        overlay.Stretch(Media::Stretch::Fill);
        overlay.HorizontalAlignment(image.HorizontalAlignment());
        overlay.VerticalAlignment(image.VerticalAlignment());
        overlay.Margin(image.Margin());
        overlay.Width(image.ActualWidth());
        overlay.Height(image.ActualHeight());
        overlay.Source(glyph.imageTint);
        Controls::Grid::SetColumn(overlay, Controls::Grid::GetColumn(image));
        Controls::Grid::SetRow(overlay, Controls::Grid::GetRow(image));
        siblings.InsertAt(index + 1, overlay);
        glyph.imageOverlay = overlay;
    } else {
        glyph.imageOverlay.Width(image.ActualWidth());
        glyph.imageOverlay.Height(image.ActualHeight());
    }
    glyph.imageOverlay.Opacity(1.0);
    glyph.paintedTint = ink;
}
bool IsFullscreenOn(HMONITOR monitor, RECT display) {
    HWND foreground = GetForegroundWindow();
    if (!foreground || MonitorFromWindow(foreground, MONITOR_DEFAULTTONULL) != monitor) {
        return false;
    }
    wchar_t name[32]{};
    GetClassNameW(foreground, name, ARRAYSIZE(name));
    if (!wcscmp(name, L"Progman") || !wcscmp(name, L"WorkerW") ||
        !wcscmp(name, L"Shell_TrayWnd") || !wcscmp(name, L"Shell_SecondaryTrayWnd")) {
        return false;
    }
    RECT bounds{};
    if (!GetWindowRect(foreground, &bounds)) {
        return false;
    }
    const auto style = GetWindowLongPtrW(foreground, GWL_STYLE);
    return (style & WS_CAPTION) != WS_CAPTION &&
           bounds.left <= display.left + 2 && bounds.top <= display.top + 2 &&
           bounds.right >= display.right - 2 && bounds.bottom >= display.bottom - 2;
}

bool UpdateTray(Tray& tray) {
    const HMONITOR monitor = MonitorFromWindow(tray.window, MONITOR_DEFAULTTONEAREST);
    MONITORINFO screen{sizeof(screen)};
    RECT taskbar{}, visible{};
    if (!IsWindowVisible(tray.window) || !GetWindowRect(tray.window, &taskbar) ||
        !GetMonitorInfoW(monitor, &screen) ||
        !IntersectRect(&visible, &taskbar, &screen.rcMonitor)) {
        return false;
    }
    const LONG width = taskbar.right - taskbar.left;
    const LONG height = taskbar.bottom - taskbar.top;
    const bool mostlyVisible = width >= height
        ? (visible.bottom - visible.top) * 4 >= height * 3
        : (visible.right - visible.left) * 4 >= width * 3;
    if (!mostlyVisible || IsFullscreenOn(monitor, screen.rcMonitor)) {
        return false;
    }
    auto root = tray.root.get();
    if (!root || !root.XamlRoot()) {
        auto xaml = ReadRoot(tray.window);
        root = xaml ? FindTray(xaml.Content().try_as<DependencyObject>()) : nullptr;
        if (!root) {
            return false;
        }
        tray.root = winrt::make_weak(root);
        tray.nextDiscovery = 0;
    }
    const auto now = GetTickCount64();
    if (now >= tray.nextDiscovery) {
        for (auto& glyph : tray.glyphs) {
            glyph.present = false;
        }
        Collect(tray, root);
        for (auto& glyph : tray.glyphs) {
            if (!glyph.present) {
                Restore(glyph);
            }
        }
        std::erase_if(tray.glyphs, [](Glyph const& glyph) { return !glyph.present; });
        tray.nextDiscovery = now + 500;
    }
    DWORD light = 0, size = sizeof(light);
    if (RegGetValueW(HKEY_CURRENT_USER,
            LR"(Software\Microsoft\Windows\CurrentVersion\Themes\Personalize)",
            L"SystemUsesLightTheme", RRF_RT_REG_DWORD, nullptr, &light, &size) != ERROR_SUCCESS)
        light = root.ActualTheme() == ElementTheme::Light;
    for (auto& glyph : tray.glyphs) {
        if (auto element = glyph.element.get()) {
            auto image = element.try_as<Controls::Image>();
            if (image && image.Opacity() > 0) TintIcon(glyph, image, light ? 0 : 1);
        }
    }
    return !tray.glyphs.empty();
}
bool Tick() {
    try {
        QUERY_USER_NOTIFICATION_STATE notificationState{};
        if (SUCCEEDED(SHQueryUserNotificationState(&notificationState)) &&
            notificationState == QUNS_RUNNING_D3D_FULL_SCREEN) {
            return false;
        }
        auto& trays = Trays();
        std::erase_if(trays, [](Tray& tray) {
            if (IsWindow(tray.window)) {
                return false;
            }
            RestoreTray(tray);
            return true;
        });
        EnumThreadWindows(GetCurrentThreadId(), [](HWND window, LPARAM) -> BOOL {
            wchar_t cls[40]{};
            if (!GetClassNameW(window, cls, ARRAYSIZE(cls)) ||
                (wcscmp(cls, L"Shell_TrayWnd") &&
                 wcscmp(cls, L"Shell_SecondaryTrayWnd"))) {
                return TRUE;
            }
            auto& current = Trays();
            if (std::none_of(current.begin(), current.end(),
                    [window](Tray const& tray) { return tray.window == window; })) {
                try {
                    current.push_back(Tray{.window = window});
                } catch (...) {
                    return FALSE;
                }
            }
            return TRUE;
        }, 0);
        bool active = false;
        for (auto& tray : trays) {
            active = UpdateTray(tray) || active;
        }
        return active;
    } catch (...) {
        // Tray elements may be rebuilt while being inspected. Retry next tick.
        return false;
    }
}

void RestoreAll() {
    for (auto& tray : Trays()) {
        try {
            RestoreTray(tray);
        } catch (...) {
        }
    }
    std::vector<Tray>().swap(Trays());
}

LRESULT CALLBACK SamplerProc(HWND window, UINT msg, WPARAM wParam, LPARAM lParam) {
    if (msg == WM_TIMER && wParam == kSampleTimer) {
        if (!g_unloading.load()) {
            const UINT active = g_activePollMs.load();
            const UINT interval = Tick() ? active : std::max(active, kIdlePollMs);
            if (interval != g_interval && SetTimer(window, kSampleTimer, interval, nullptr)) {
                g_interval = interval;
            }
        }
        return 0;
    }
    if (msg == WM_DESTROY) {
        KillTimer(window, kSampleTimer);
        RestoreAll();
        g_samplerWindow = nullptr;
    }
    return DefWindowProcW(window, msg, wParam, lParam);
}

void StartOnTaskbarThread() {
    std::lock_guard lock(g_samplerLifecycle);
    if (g_samplerWindow.load() || g_unloading.load()) {
        return;
    }
    HWND sampler = CreateWindowExW(0, kSamplerClass, L"", 0, 0, 0, 0, 0,
                                   HWND_MESSAGE, nullptr, g_module, nullptr);
    const UINT interval = g_activePollMs.load();
    if (!sampler || !SetTimer(sampler, kSampleTimer, interval, nullptr)) {
        if (sampler) {
            DestroyWindow(sampler);
        }
        Wh_Log(L"Could not start the taskbar timer.");
        return;
    }
    g_samplerWindow = sampler;
    g_interval = interval;
}

void StartForWindow(HWND window) {
    DWORD pid = 0;
    const DWORD tid = GetWindowThreadProcessId(window, &pid);
    if (!tid || pid != GetCurrentProcessId()) {
        return;
    }
    if (tid == GetCurrentThreadId()) {
        StartOnTaskbarThread();
        return;
    }
    HHOOK hook = SetWindowsHookExW(WH_CALLWNDPROC,
        [](int code, WPARAM wParam, LPARAM lParam) -> LRESULT {
            if (code == HC_ACTION) {
                const auto& msg = *reinterpret_cast<CWPSTRUCT*>(lParam);
                if (msg.message == g_controlMessage) {
                    StartOnTaskbarThread();
                }
            }
            return CallNextHookEx(nullptr, code, wParam, lParam);
        }, nullptr, tid);
    if (hook) {
        SendMessageW(window, g_controlMessage, 0, 0);
        UnhookWindowsHookEx(hook);
    }
}

void WINAPI StartHook(void* object) {
    g_originalStart(object);
    StartOnTaskbarThread();
}

}  // namespace

BOOL Wh_ModInit() {
    Wh_Log(L"Maple tray contrast v" WH_MOD_VERSION L" loaded");
    g_controlMessage = RegisterWindowMessageW(L"Windhawk.MapleTrayContrast.Control");
    auto module = LoadLibraryExW(L"taskbar.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32);
    if (!module || !g_controlMessage ||
        !GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS |
                                GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
                            kSamplerClass, &g_module)) {
        return FALSE;
    }
    WindhawkUtils::SYMBOL_HOOK taskbarDllHooks[] = {
        {{LR"(const CTaskBand::`vftable'{for `ITaskListWndSite'})"}, &g_primarySite},
        {{LR"(const CSecondaryTaskBand::`vftable'{for `ITaskListWndSite'})"},
         &g_secondarySite, nullptr, true},
        {{L"public: virtual class std::shared_ptr<class TaskbarHost> __cdecl CTaskBand::GetTaskbarHost(void)const "},
         &g_primaryHost},
        {{L"public: virtual class std::shared_ptr<class TaskbarHost> __cdecl CSecondaryTaskBand::GetTaskbarHost(void)const "},
         &g_secondaryHost, nullptr, true},
        {{L"public: int __cdecl TaskbarHost::FrameHeight(void)const "}, &g_frameHeight},
        {{L"public: void __cdecl std::_Ref_count_base::_Decref(void)"}, &g_releaseHost},
        {{L"public: virtual void __cdecl TrayUI::StartTaskbar(void)"},
         &g_originalStart, StartHook, true},
    };
    if (!WindhawkUtils::HookSymbols(module, taskbarDllHooks, ARRAYSIZE(taskbarDllHooks))) {
        Wh_Log(L"Could not resolve the Windows 11 XAML taskbar symbols.");
        return FALSE;
    }
    WNDCLASSW sampler{};
    sampler.lpfnWndProc = SamplerProc;
    sampler.hInstance = g_module;
    sampler.lpszClassName = kSamplerClass;
    if (!RegisterClassW(&sampler)) {
        Wh_Log(L"Could not register the taskbar sampler window.");
        return FALSE;
    }
    return TRUE;
}

void Wh_ModAfterInit() {
    StartForWindow(FindWindowW(L"Shell_TrayWnd", nullptr));
}

void Wh_ModBeforeUninit() {
    HWND sampler;
    {
        std::lock_guard lock(g_samplerLifecycle);
        g_unloading = true;
        sampler = g_samplerWindow.load();
    }
    // Close on the owner thread without holding the startup lock.
    if (sampler) {
        SendMessageW(sampler, WM_CLOSE, 0, 0);
    }
    UnregisterClassW(kSamplerClass, g_module);
}
