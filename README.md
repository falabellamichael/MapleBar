<p align="center"><img src="docs/images/Maple-Sunset.png" width="780" alt="Maple Sunset, with maple leaves over a mountain lake"></p>

# 🍁 Maple Bar

[![GitHub Downloads (all releases)](https://img.shields.io/github/downloads/falabellamichael/MapleBar/total?style=flat-square&logo=github&label=Downloads&color=2ea44f)](https://github.com/falabellamichael/MapleBar/releases)
[![GitHub Downloads (latest release)](https://img.shields.io/github/downloads/falabellamichael/MapleBar/latest/total?style=flat-square&logo=github&label=Latest%20Release&color=0969da)](https://github.com/falabellamichael/MapleBar/releases/latest)

**A Windows desktop bar with a pinned AI workspace, a local notebook, and eleven illustrated themes.**

**[Download Maple Bar for Windows 11 x64](https://github.com/falabellamichael/MapleBar/releases/latest)** · [Windows build](https://github.com/falabellamichael/MapleBar/actions/workflows/maple.yml) · [Native edition guide](blood/README.md)

Maple Bar runs natively in Blood. Open PowerShell from the terminal icon or click the box to see which local AI models are using VRAM and RAM.

Check CPU and GPU activity, jump into your calendar, or ask an assistant about the page you’re reading. Pick a theme once and carry its colors across Maple, the Windows taskbar or RustyFiles One bar, and supported Windhawk surfaces.

![Maple Bar with app launchers, live meters, notifications and clock](docs/images/bar-1366-light.png)

<p align="center">
  <a href="https://github.com/falabellamichael/MapleBar/releases/latest"><strong>Download Maple Bar for Windows x64</strong></a> ·
  <a href="#install-maple-bar">Install</a> ·
  <a href="docs/Commands.md">Slash commands</a> ·
  <a href="#windows-taskbar-and-windhawk">Windhawk</a> ·
  <a href="#rustyfiles-one-bar">RustyFiles</a> ·
  <a href="#connect-your-apps">Connections</a> ·
  <a href="#restore-or-remove">Restore</a>
</p>

<p align="center">
  <img src="docs/images/Maple.png" width="29%" alt="Maple settings and live graph controls">
  <img src="docs/images/AI-narrow.png" width="33%" alt="A pinned Maple AI conversation with provider tabs and PC tools">
  <img src="docs/images/Themes.png" width="29%" alt="The eleven illustrated themes in the picker">
</p>

## Choose your setup

| What you want | Install in this order | Administrator access |
| --- | --- | --- |
| Bar, notebook, calendar view and live meters | [Maple Bar](#install-maple-bar) | No |
| The Windows 11 taskbar with Maple colors | Maple → [Maple Mono](#fonts-and-color-modes) → [Taskbar Styler](#windows-taskbar-and-windhawk) → [sync helper](#automatic-windhawk-sync) | Windhawk and helper installation |
| Matching Explorer, Start, notifications, Alt+Tab and islands | Windows setup above → [optional stylers and islands](#optional-windows-surfaces) → [Maple Daily](#maple-daily-in-windows-search) | Windhawk mod installation |
| RustyFiles as the desktop shell | [RustyFiles portable](#rustyfiles-one-bar) → native themes → One bar → optional [pinned work area](#reserve-space-for-a-pinned-panel) | Maple theme copy and per-user preferences run unelevated |
| AI, browser, music, chat and account integrations | Add only the [connections](#connect-your-apps) you use | Depends on the external application |

**Choose the taskbar that actually draws your desktop.** If Explorer owns it, use the Windows instructions. If RustyFiles owns it, use the native RustyFiles themes. You can keep both sets installed. Windhawk taskbar rules have no Explorer surface to paint while the replacement shell is active.

## Install Maple Bar

### Native Blood edition

1. Open the [latest release](https://github.com/falabellamichael/MapleBar/releases/latest). Download the **Maple-Bar-Blood-YY.MM.XX-Windows-x64.zip** installer and **SHA256SUMS.txt**. The unsigned installer shows the year, month and revision, for example **26/12/01**. Run `Get-FileHash .\Maple-Bar-Blood-26.12.01-Windows-x64.zip -Algorithm SHA256` with the downloaded filename and compare the checksum.
2. **Upgrading from another version?** Save your conversation text and drafts, back up `%LOCALAPPDATA%\MapleBar`, then quit Maple. Use the previous build’s matching installer to remove it before switching editions. See [Restore or remove](#restore-or-remove).
3. Extract the entire ZIP. Keep `Files` beside `Install Maple Bar.exe`. Open the installer as your usual Windows user and choose **Install and open**. Keep the installer for removal. The desktop and installer run without .NET or the Blood compiler.
4. Use the maple leaf for themes and the sparkle for Maple AI. Maple can change Windows colors and reserve desktop space. See [Fonts and color modes](#fonts-and-color-modes) for opt-out instructions.

The [native guide](blood/README.md) covers the new shortcuts, connector locations, setup and removal. Optional integrations require their own services. If you already use Maple's Windhawk sync, open **Update Maple colors.cmd** in the extracted ZIP and approve the Windows prompt. Select your theme again to refresh Start and Windows Search. The regular installer runs per user. First-time Windhawk setup is separate.

### Classic .NET edition · v0.3.3

1. Open the [v0.3.3 release](https://github.com/falabellamichael/MapleBar/releases/tag/v0.3.3). Download **Maple-Bar-Offline-Windows-x64.zip** for a bundled runtime or **Maple-Bar-Compact-Windows-x64.zip** if you already have the [Microsoft .NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Both contain the same theme and connection kit.
2. Compare `Get-FileHash .\Maple-Bar-Offline-Windows-x64.zip -Algorithm SHA256` with the corresponding line of `SHA256SUMS.txt`. Adjust the name for Compact. The packages are unsigned. Inspect the [setup source](https://github.com/falabellamichael/MapleBar/tree/main/packaging) or [build locally](#build-from-source) if you prefer.
3. Extract the whole ZIP. Keep `Files` beside `Install Maple Bar.exe`. **Before the first launch**, note your current Windows and app colors in **Settings → Personalization → Colors**. Maple normally matches both modes to its theme so Windows can select matching icons for Start and the taskbar. To keep both unchanged, use the opt-out below first.
4. Open **Install Maple Bar.exe** as your usual Windows user. Review the sign-in and Windhawk options. **Leave the Windhawk box clear to keep existing profiles and sync preferences.** If you want the bundled styles, back up your Windhawk settings first. Choose **Install and open**. Keep the installer for removal. If an older build is installed, use [the update steps](#restore-or-remove).
5. Open the maple leaf at top left → **Theme**. Select **Lemonade Light**. Click the sparkle on the left rail to open Maple AI. Try the calendar and pencil without signing in to any AI service.

The installer copies the application to `%LOCALAPPDATA%\Programs\MapleBar` and creates a Start menu entry. Selecting the Windhawk option enables Windows and Windhawk sync and requests administrator approval to install the helper, register its task and import the bundled styles for installed stylers. The runtime and local features work offline. Online services need an internet connection.

**Where to run commands** — use the extracted `Maple Bar\Guide` folder or the root of a Git clone. Open PowerShell in that folder. Use a normal 64-bit PowerShell window unless a step explicitly asks for elevation. Build commands require the source checkout.

## Make it yours

| Family | Light | Dark | Scene |
| --- | --- | --- | --- |
| Maple | Maple Sunset | Maple Dusk | Mountains, lake and falling leaves |
| Japanese Cherry Blossom | Sakura Light | Sakura Dark | Cherry branches and blossoms |
| Coffeehouse | Iced Capp Light | Espresso Dark | A lakeside cabin and a riverside café |
| Soda fountain | Pepsi Light | Coca-Cola Dark | A seaside pier and a neon diner |
| Nature Pack | Lemonade Light | Poison Dart Frog | Citrus coast and a moonlit waterfall |
| Tokyo | — | Tokyo Night | Neon skyline and a rainy street |

![Lemonade Light and Poison Dart Frog](docs/images/Nature-Pack.png)

<details>
<summary><strong>Preview the drinks, Tokyo Night and all eleven Maple AI palettes</strong></summary>

![Coffeehouse and soda fountain artwork](docs/images/Maple-Drinks.png)

![Tokyo Night street](docs/images/Tokyo-Night.png)

![All eleven Maple AI header colors](docs/images/Maple-AI-logos.png)

</details>

- Right-click the top strip or open the leaf → **Theme**. **Dark mode** swaps the two members of a family. Tokyo Night stands alone. The artwork switch hides the scenery while retaining the palette and icons.
- **Sidebar** shows or hides the rail. **Sidebar on right** moves the rail and its panels to the right edge, and the panels then open toward the left. Pin the AI panel or calendar, drag the border that faces the screen interior to resize, press **Esc** to cancel a drag, or double-click the edge to return to 426 logical pixels. The two panels share the saved width.
- **[Repair theme sync](#repair-theme-sync)** reapplies your theme to enabled integrations and refits the desktop. You can also select the current theme again to refresh its colors.
- If maximized windows overlap Maple, right-click the top bar and choose **Refit Maple**. It realigns the bars and open panel without restarting Maple or changing your saved width. You can also use **Maple AI settings → Refit Maple** to see how much screen space remains for apps.
- **Win + Alt + J** focuses the bar when the shortcut is free. Use the arrow keys to move, **Enter** to activate and **Esc** to close a menu. Click a performance meter for 60 seconds of samples.
- The pencil creates a local note. Save with **Ctrl + Enter**. The clock opens the agenda. A new Google event requires the optional calendar integration below.
- The Apps menu finds installed Start shortcuts for OpenCode, Hermes, VS Code and Vivaldi. In the Blood edition the terminal opens PowerShell and the box shows [loaded models](blood/README.md#top-bar-shortcuts). The classic .NET edition uses [PowerToys Command Palette](https://learn.microsoft.com/en-us/windows/powertoys/command-palette/overview) for these two buttons.

## Fonts and color modes

Maple includes [Maple Mono](https://github.com/subframe7536/maple-font) Regular and Bold as private app resources. To match the shell, open [Fonts](Fonts) and install both TTFs for your Windows user **before** applying the Windhawk presets. Restart the affected application if it still shows the old font. You can leave Windows’ default UI font alone.

At launch and when you select a theme, Maple sets both `SystemUsesLightTheme` and `AppsUseLightTheme` under the current user's Windows Personalize key to `1` for light themes or `0` for dark themes. This lets Windows choose a dark icon on a light surface and a light icon on a dark surface when an app supplies both. This works with or without Windhawk. Apps with explicit overrides can keep them.

Windhawk users can check **Start → Pinned**, **Search → Recent searches** and the taskbar clock, volume and network icons after switching between Pepsi Light and Tokyo Night. Apps can supply a separate, fixed image for the notification area. If a monochrome tray image stays white on a light taskbar, Windhawk offers [Adaptive Tray Contrast](https://windhawk.net/mods/adaptive-tray-contrast) as an optional mod. Review its background sampling and settings before installing it. Maple does not install it.

To leave Windows colors alone, run this before launch or before changing themes.

```powershell
$maple = 'HKCU:\Software\MapleBar'
if (!(Test-Path $maple)) { New-Item -Path $maple | Out-Null }
New-ItemProperty -Path $maple -Name SyncWindowsColors -PropertyType DWord -Value 0 -Force | Out-Null
```

Use `1` to resume. Each switch is a separate DWORD under `HKCU\Software\MapleBar`. Reselect a theme after changing a switch.

| Switch | Default | Effect of `1` |
| --- | --- | --- |
| `SyncWindowsColors` | On | Set the two per-user Windows color modes |
| `SyncWindhawk` | On if configured | Request a palette change through the installed helper when the Blob profile is active |
| `SyncRustyFiles` | Off | Update the supported portable profile and matching add-on palette |

Turning a switch off stops future updates. It leaves the last colors in place.

## Windows taskbar and Windhawk

### Set up the Windows taskbar

1. Install [Windhawk](https://windhawk.net/) using its regular Windows installer. The helper expects the installed 64-bit registry layout. A portable INI setup can use manual imports but will not respond to the scheduled helper.
2. In **Explore**, install and enable [Windows 11 Taskbar Styler](https://windhawk.net/mods/windows-11-taskbar-styler). Open **Details → Advanced → Mod settings**. Copy the current JSON to a separate backup file, even if it looks nearly empty. Repeat this backup for each additional mod you change.
3. Open [windows-11-taskbar-styler.json](themes/Windhawk/windows-11-taskbar-styler.json) as plain text. On GitHub use **Raw**. Replace the mod settings JSON with that one file and save. Importing replaces existing rules for this mod. Merge manually if you need to preserve a different customization.
4. Confirm **Blob** is selected. Check for a sunset gradient, readable time and date, active-app highlight, tray icons and an Alt+Tab highlight. This preset already works as a fixed Maple Sunset theme. Stock Blob alone lacks Maple’s named resources.
5. For live theme switching, continue to the helper section. If the taskbar disappears or becomes unreadable, disable Taskbar Styler in Windhawk, then restore your previous JSON before enabling it again.

### Optional Windows surfaces

Import each Styler file into its own mod using the same **Advanced → Mod settings** procedure. Save one at a time. Open the corresponding surface before adding the next mod.

| Windhawk mod | Setup | What to inspect |
| --- | --- | --- |
| [Windows 11 File Explorer Styler](https://windhawk.net/mods/windows-11-file-explorer-styler) | [Explorer JSON](themes/Windhawk/windows-11-file-explorer-styler.json) | Tabs, navigation, address and command bars, flyouts and context menus |
| [Windows 11 Notification Center Styler](https://windhawk.net/mods/windows-11-notification-center-styler) | [Notification JSON](themes/Windhawk/windows-11-notification-center-styler.json) | **Win + N**, **Win + A**, calendar, media, toast text and icons |
| [Windows 11 Start Menu Styler](https://windhawk.net/mods/windows-11-start-menu-styler) | [Start JSON](themes/Windhawk/windows-11-start-menu-styler.json) | Start, Search, flyout menus and optional Maple Daily |
| [Dynamic Island for Windows](https://windhawk.net/mods/dynamic-island-for-windows) | Open **Themes**, choose **Custom** for the preset and accent. Merge the [ten theme fields](themes/Windhawk/dynamic-island-colors.json) into your existing JSON. **Do not replace your full island configuration with this fragment.** | Accent, contour, background, primary and secondary text, Maple Mono. The helper selects custom index `8`. |
| [Mac Island Dock](https://windhawk.net/mods/mac-island-dock) | Enable and open it once so its local storage exists. Save your current colors and choose **Custom** in the mod. | The helper selects custom index `7`, background, text, icons and the calendar’s today marker. It writes the mod’s local color settings. |

The islands are independent. Start with one to avoid overlapping overlays. Keep your preferred size, placement and opacity. Maple ships color settings, not modified Windhawk binaries. The presets were designed around Taskbar Styler 1.11.2, Explorer Styler 1.7.2, Start Styler 1.8 and Notification Center Styler 1.8. Control names can change with Windows or mod updates.

### Automatic Windhawk sync

The helper is optional. It applies a fixed set of colors to compatible enabled mods in the machine-wide Windhawk store. **This can affect other accounts on the PC.** Maple itself runs as your normal user. The installer creates an on-demand task under that same user at highest privileges with no saved password and no automatic triggers. The task can run only the fixed helper in a protected Program Files folder.

1. Review [TaskbarPalette.cs](TaskbarPalette.cs), [WindhawkPalette.cs](WindhawkPalette.cs) and [Install-TaskbarSync.ps1](Install-TaskbarSync.ps1). Confirm the taskbar preset above is active. Do not run a copy from an untrusted source.
2. Open **64-bit Windows PowerShell 5.1** as your regular user in the guide or source folder. Build the helper using the Windows .NET Framework compiler. No Visual Studio installation is required for this step.

```powershell
$helper = Join-Path $env:TEMP ('MapleTaskbar-' + [guid]::NewGuid() + '.exe')
$csc = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /platform:x64 /optimize+ /define:TASKBAR_HELPER "/out:$helper" .\TaskbarPalette.cs .\WindhawkPalette.cs
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$hash = (Get-FileHash -LiteralPath $helper -Algorithm SHA256).Hash
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$helper
$hash
$sid
```

3. Keep those three outputs. Open **64-bit Windows PowerShell 5.1 as administrator** with the **same Windows account** and return to the same folder. Supply the values you recorded. The installer checks the SID and hash. Confirm the validation message before running the final line.

```powershell
$helper = Read-Host 'Path to the helper you compiled'
$hash = Read-Host 'SHA256 recorded after compilation'
$sid = Read-Host 'SID recorded after compilation'
.\Install-TaskbarSync.ps1 -Helper $helper -Sha256 $hash -UserSid $sid -ValidateOnly
# After successful validation, install the protected helper and task.
.\Install-TaskbarSync.ps1 -Helper $helper -Sha256 $hash -UserSid $sid
```

4. Close the elevated window. In Maple, change from **Maple Sunset** to **Tokyo Night**. Open Start and Explorer and inspect the clock and tray. Give the shell several seconds to refresh. In a normal window check the request and the last task run.

```powershell
Get-ItemPropertyValue -Path 'HKCU:\Software\MapleBar' -Name TaskbarTheme
Get-ScheduledTaskInfo -TaskName 'MapleBar-TaskbarTheme' |
    Select-Object LastRunTime, LastTaskResult
Get-Content "$env:LOCALAPPDATA\MapleBar\session.log" -Tail 12
```

The first command should report `TokyoNight`. A selection that already matches can skip the task. Result `0` means the helper completed, `1` an invalid selection, `2` a missing or disabled taskbar mod, `3` an incompatible profile, and `4` a registry or helper error. A zero result alone does not prove optional mods are installed. Check each surface visually.

**Keep the rule order.** The helper recognizes Maple’s resource pairs, taskbar controls 11–15, and matching Explorer, notification and Start selectors. Reordered or occupied slots can block a mod. Preserve the mod backup, compare the JSON, and restore the matching preset instead of forcing registry writes. The [source](WindhawkPalette.cs) lists each compatibility check.

**Updating an existing helper** — build the new file as above. In the elevated window, use the new path and hash, then read the installed hash with `$old = (Get-FileHash "$env:ProgramFiles\MapleBarTaskbar\MapleTaskbar.exe").Hash`. Validate with `.\Update-TaskbarSync.ps1 -Helper $helper -Sha256 $hash -PreviousSha256 $old -ValidateOnly`. After success, repeat without `-ValidateOnly`. The installer refuses to reuse an existing directory.

### Maple Daily in Windows Search

This optional panel shows public GitHub projects and Hugging Face models on the empty Windows Search home page. It requests public feeds without account cookies, keeps preferences and the last successful feed in Search WebView storage, and gives the normal layout back when you type.

1. Install the Start preset **first**. Reimporting that JSON later clears its custom JavaScript field.
2. Read the [panel source](themes/Windhawk/Maple-Daily/panel.js) and [feed code](themes/Windhawk/Maple-Daily/feeds.mjs). In a release open `Guide\themes\Windhawk\Maple-Daily\Maple-Daily.js`. For a Git checkout, [build the preset](#build-from-source).
3. In Start Menu Styler → **Settings → Search WebView custom JavaScript code**, back up any existing script. Paste the entire built file into an empty field and save. Never paste a personal key or merge scripts you have not reviewed.
4. Press **Win + S** with an empty query. Try **Filters**, **Refresh** and the page counter. Use the minus button to collapse the panel. Clear the custom field or restore your original script to remove it. The helper recolors only a recognized Maple Daily build.

## RustyFiles One bar

This path uses RustyFiles’ own TOML palettes, landscape artwork and folder icons. It does not require Windhawk. The Windows x64 repair supports a [1.3.4 download](https://github.com/gelenmedya/rustyfiles/releases/tag/v1.3.4) and a [1.3.5 local build](https://github.com/gelenmedya/rustyfiles/releases/tag/v1.3.5).

1. If you already use RustyFiles, locate your profile before proceeding. For a new portable installation, extract **rustyfiles-win-Portable.zip** so that `rustyfiles.exe`, `.portable`, `current` and `data` are directly inside `%LOCALAPPDATA%\Programs\RustyFiles` after the first run. Launch the portable app once. Do not move an existing install or add a fake marker to a nonportable install.
2. Use **RustyFiles → Settings → Dock** to select **One bar**. Keep your chosen edge, size and auto-hide. A file manager window alone does not replace the Windows taskbar. Use [RustyFiles’ own setup and recovery instructions](https://github.com/gelenmedya/rustyfiles/tree/v1.3.2) if you choose to make it your shell. Maple does not change your shell or configure its recovery mechanism.
3. Quit Maple. Finish any changes in RustyFiles settings and close the settings window. Keep your shell running. Back up the portable settings and themes outside the application directory. If you use HyperTask or HyperSnip, also back up the existing roaming profile. Keep these local backups private.

```powershell
$rf = Join-Path $env:LOCALAPPDATA 'Programs\RustyFiles'
$data = Join-Path $rf 'data'
$save = Join-Path $env:LOCALAPPDATA ('MapleBackups\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
if (!(Test-Path "$rf\.portable") -or !(Test-Path "$data\settings.toml")) { throw 'Check the portable profile location first' }
New-Item -ItemType Directory -Path $save | Out-Null
Copy-Item -LiteralPath "$data\settings.toml" -Destination $save
if (Test-Path "$data\themes") { Copy-Item -LiteralPath "$data\themes" -Destination $save -Recurse }
if (Test-Path "$env:APPDATA\rustyfiles") { Copy-Item -LiteralPath "$env:APPDATA\rustyfiles" -Destination "$save\roaming" -Recurse }
$save
```

4. Preview the missing files, then copy the [eleven folders](themes/RustyFiles) into `data\themes`. The copy script leaves existing files alone. Write down the backup path printed above. Avoid placing themes inside `current`, which RustyFiles can replace during updates.

```powershell
.\themes\Install-RustyThemes.ps1 -WhatIf
.\themes\Install-RustyThemes.ps1
```

5. Opt in as the current user. Start Maple and select **Lemonade Light**.

```powershell
$maple = 'HKCU:\Software\MapleBar'
if (!(Test-Path $maple)) { New-Item -Path $maple | Out-Null }
New-ItemProperty -Path $maple -Name SyncRustyFiles -PropertyType DWord -Value 1 -Force | Out-Null
```

6. Allow about five seconds for One bar to reload. Toggle **Dark mode**. The dock should follow **Poison Dart Frog**. Reopen a window that still shows the previous theme. Verify the profile without printing unrelated settings.

```powershell
Select-String -LiteralPath "$env:LOCALAPPDATA\Programs\RustyFiles\data\settings.toml" -Pattern '^(theme|theme_folder|accent_color|dock_bar_app_theme)\s*='
```

**What changes** — [RustyTheme.cs](https://github.com/falabellamichael/MapleBar/blob/main/RustyTheme.cs) updates `theme`, `theme_folder`, `accent_color`, `dock_text_color`, `dock_bar_app_theme`, `dock_backdrop_always`, `dock_maximized_backdrop` and `dock_backdrop_hide_maximized`. When present, `menu_material` is set to `solid` so text and menu backgrounds use the same palette. Maple leaves pinned apps, dock placement, sizing and auto-hide alone. It can create a missing `theme.toml` on demand. The full pack adds artwork and icons.

Maple rechecks on launch, theme change and taskbar recreation. An unfamiliar settings layout is skipped and recorded in `session.log`. For a different RustyFiles profile location, copy the theme folders into that profile’s themes directory and select them manually. Do not enable automatic sync for an unrelated installation.

**HyperTask and HyperSnip** look under `%APPDATA%\rustyfiles`. With RustyFiles sync enabled, Maple can publish a small appearance-only settings file and missing palette there. If a separate profile already owns that file, Maple skips it. Do not delete an independent profile to force sync.

### Repair theme sync

Open Maple’s top-left menu and choose **Repair theme sync**. Maple reapplies the selected colors, checks the enabled integrations and refits the desktop. Explorer and RustyFiles stay open. You can use Windows and RustyFiles sync together. Windhawk requires the helper and a supported taskbar profile.

Maple AI also offers the repair when it detects a mismatch. Disabled sync settings stay off. The action disappears when no supported integration is enabled. Use **Refit Maple** for layout alone.

### Repair live themes after a RustyFiles update

If the dock changes color but an open file window stays on its previous theme, choose **Repair RustyFiles themes** in Maple’s top-left menu. Maple checks about every 20 seconds while sync is enabled and shows the action only when the live refresh marker is missing. Both Maple downloads include the repair scripts and patch.

1. Use this optional repair only for portable RustyFiles running **beside Windows Explorer**. If RustyFiles is your Windows shell, keep the standard theme setup above.
2. For supported 1.3.4 installations, Maple can download an unsigned custom build from MapleBar on GitHub and verify its SHA-256. For offline use, download the [separate repair ZIP](https://github.com/falabellamichael/MapleBar/releases/download/v0.3.3/Maple-RustyFiles-1.3.4-Windows-x64.zip), compare its checksum with `SHA256SUMS.txt`, extract the whole archive and open **Repair Maple Dock.cmd**. No Rust toolchain is needed for this build.
3. Finish file transfers. Type **YES** to back up and replace `current\rustyfiles.exe` and restart the running file manager and dock. Maple keeps running. Switch from Tokyo Night to Pepsi Light and right-click an empty area in an open folder to check the menu contrast.

Automatic updates stay enabled. An update can replace the modified executable. For 1.3.5, **BUILD** downloads the matching source and runs a local build and tests. A repeat repair of the same stock build can reuse the tested copy. If a later release changes the source layout, check for a Maple update. The daily compatibility check tests whether the patch still applies. It never installs software. The [repair guide](repair/RustyFiles/README.txt) covers prerequisites, backup and recovery.

### Reserve space for a pinned panel

With Explorer, Maple requests normal Windows appbars. With RustyFiles as the shell, Maple floats by default so two apps do not continually resize the same desktop.

For a reserved top strip and pinned left panel under RustyFiles, first record the existing user value. The [RustyFiles work area switch](https://github.com/gelenmedya/rustyfiles/blob/v1.3.2/crates/rf-app/src/shell/live.rs) affects **all** of its monitors. Maple reserves only the primary desktop. Keep the default if you depend on RustyFiles reserving space on secondary displays.

```powershell
[Environment]::GetEnvironmentVariable('RUSTYFILES_SET_WORKAREA','User')
[Environment]::SetEnvironmentVariable('RUSTYFILES_SET_WORKAREA','0','User')
```

Save work, sign out of Windows and sign back in. Restarting Maple alone cannot change the environment inherited by a running shell. Enable **Sidebar**, open the sparkle and pin the panel. Maximize a window, wait a few seconds, then resize and unpin. The window should follow the reserved edge and regain the panel width. If another shell reclaims the area, Maple yields.

## Use the editor and slash commands

Type `/` in Maple AI or press **Ctrl+/** in the editor. The [command guide](docs/Commands.md) lists all 100 commands. Use the arrow keys to browse, Tab to complete a name and Esc to close the menu. Start a message with `//` to send a literal slash.

- Type `/spotify` for 18 playback, queue and discovery actions. Try `/spotify search jazz` or choose a row to fill in a form. Use `/tools` for the complete catalog, including connected mail, calendar and browser actions.
- Open `/editor`, then use `/open`, `/find`, `/replaceall old => new`, `/json`, `/undo` and `/save`. Each provider chat keeps its own document in memory. Save changes before quitting.
- Select text and choose `/rewrite` or `/refactor`. Review the exact request, send it and choose **Apply to editor** if the result looks right. Changes are undoable and stay in memory until you save.
- Set `/goal Finish the release notes`, then use `/continue` to prepare a message. `/goal pause`, `/goal resume` and `/goal done` control when Maple includes the goal in chat.

## Connect your apps

**Start with the sparkle → gear → Connections.** Pick a provider, refresh the model list, then ask a short question. Maple keeps separate drafts and conversations in memory. **Enter** sends, **Shift + Enter** inserts a line, **Esc** stops and the plus button clears the current provider’s chat.

Run `.\connections\Check-Maple.ps1` in a normal 64-bit PowerShell window for a local inventory. It checks file presence, flags and mod status without opening credential files or contacting accounts. An absent optional component is expected on a fresh PC.

| Feature | What to install or connect | First check |
| --- | --- | --- |
| Local notebook, graphs, apps, audio and window controls | Built in. Local notes use Windows user protection. | Pencil → save a note, or click CPU. |
| Cohere | Use your own [Cohere API key](https://dashboard.cohere.com/api-keys) in **Connections → Cohere API key → Verify and save**. No browser bridge required. | Pick an available chat model. |
| REACH | [Vivaldi AI Panel](https://github.com/falabellamichael/vivaldi-ai-panel) with the [Maple patch](#vivaldi-bridge-for-reach-codex-and-devin) and your own REACH Subscription sign-in in OpenCode. | Refresh the REACH model list. |
| Codex and Devin | Patched bridge, Node.js and the respective installed, signed-in CLI. | Check the CLI independently, pair in AI Panel, refresh in Maple. |
| Vivaldi Notes, Tasks and Calendar | Vivaldi’s local **Default** profile. Local reads need no model. | Open Notes and the clock. |
| Browser tabs, page content and mail | Patched bridge, unpacked AI Panel, site permissions and mail accounts appropriate to the tool. | **Reconnect Vivaldi tabs**, then request a tab list. |
| Google event creation | A compatible bridge exposing `vivaldi_create_event` and your own authorized Google calendar. | Verify that the tool is in the catalog before using **Save to Google**. |
| Spotify Connect and app volume | Compatible OpenCode Spotify MCP server, Node.js and your own authorized Spotify player. | Ask “Spotify devices” or “What’s playing on Spotify?” |
| Discord channels and replies | SignalREACH Discord tools, your own paired bot and a designated owner. | Confirm the bot identity before enabling replies. |
| Search and fetch | SignalREACH web adapter and Node.js. | Ask to read a public HTTPS page. |
| Weather | Built-in [Open-Meteo](https://open-meteo.com/) lookup for supported weather requests. | Ask for the current weather in a city. |
| Radeon sensors and tuning | Supported AMD hardware and drivers, bundled MapleGpu helper. | Open PC tools → Hardware tuning and inspect status. |

### Vivaldi bridge for REACH, Codex and Devin

Use [Node.js](https://nodejs.org/en/download) 24 LTS or another supported Node release with `import.meta.main`. Use the Windows x64 installation that places `node.exe` in `%ProgramFiles%\nodejs`. Have [Git for Windows](https://git-scm.com/download/win) and [Vivaldi](https://vivaldi.com/download/) installed.

The patch is pinned to [AI Panel revision 0c01565](https://github.com/falabellamichael/vivaldi-ai-panel/tree/0c0156513597e3a0156a85613a36850273bfe6ba). It adds streaming desktop adapters, the temporary browser wake page and a loopback-only listener. Review [the patch](connections/Vivaldi-Maple.patch) first. Use a new directory so existing bridge customizations stay intact.

```powershell
$bridge = Join-Path $env:LOCALAPPDATA 'Vivaldi-AI-Chat'
$patch = (Resolve-Path '.\connections\Vivaldi-Maple.patch').Path
if (Test-Path $bridge) { throw 'Existing bridge detected. Review its version and local changes before proceeding.' }
git clone https://github.com/falabellamichael/vivaldi-ai-panel.git $bridge
if ($LASTEXITCODE) { throw 'Clone failed' }
git -C $bridge checkout --detach 0c0156513597e3a0156a85613a36850273bfe6ba
if ($LASTEXITCODE) { throw 'Checkout failed' }
git -C $bridge apply --check $patch
if ($LASTEXITCODE) { throw 'Wrong bridge revision or incompatible patch' }
git -C $bridge apply $patch
if ($LASTEXITCODE) { throw 'Patch failed' }
npm.cmd --prefix $bridge ci
if ($LASTEXITCODE) { throw 'Dependency install failed' }
npm.cmd --prefix $bridge run bridge
```

1. Keep that terminal open. In another window, `Invoke-RestMethod http://127.0.0.1:47832/health` should return `ok`. Start the last command again when needed. A fresh checkout may have no Vivaldi bridge startup protocol registered. Run only one bridge on this port.
2. In Vivaldi’s **Default** profile open `vivaldi://extensions`, turn on Developer mode, choose **Load unpacked** and select `%LOCALAPPDATA%\Vivaldi-AI-Chat`. Use the supplied manifest so the wake page retains the expected extension ID.
3. Open AI Panel → gear. Use your own provider sign-ins. For CLI accounts, sign in with the corresponding CLI first, then use **Pair / test**. For REACH, sign in to **REACH Subscription** in OpenCode too. Maple reads that account’s existing subscription entry for REACH calls.
4. In Maple refresh the provider and select a model. For browser tools use **Connections → Reconnect Vivaldi tabs**. Allow only the sites you want the extension to read. Browser access and model access are separate.
5. Maple uses the local bridge store in `%APPDATA%\vivaldi-ai-panel`. Codex and Devin chat use a private standard-input/output exchange with the patched adapter. Keep the listener on loopback. Never post the store, OpenCode auth file, account files or authorization headers in issues.

### Local data, mail and calendar

Maple reads Vivaldi’s `Default\Notes` and calendar database under `%LOCALAPPDATA%\Vivaldi\User Data`. It skips trash and hidden, deleted or canceled calendar entries. It displays occurrences saved locally. Edit Vivaldi notes and tasks in Vivaldi. New Maple notes live in `%LOCALAPPDATA%\MapleBar\notebook.dpapi`.

The public bridge revision supports browser and mail tools. Mail sending requires its own configured account. Calendar writes, draft saving and expanded tools depend on the bridge’s actual catalog. **The public patch does not add a Google OAuth grant or the event-writing service.** With a compatible calendar provider, use **Clock → + Event**, check the primary destination and conflicts, and confirm. Check the real calendar before retrying an uncertain save.

### Spotify, Discord and web tools

These integrations expect external components. The release includes Maple’s adapters. It does not redistribute a private account service, third-party logins, a Spotify server or bot credentials.

- **Spotify** — install your compatible OpenCode Spotify MCP directory, including its own dependencies, at `%LOCALAPPDATA%\opencode-spotify`. Its entry point is `server.mjs` and it must support the [five Spotify tools](https://github.com/falabellamichael/MapleBar/blob/main/SpotifyLink.cs) over standard input/output. Authorize playback in that connector and start a player. The local mixer path can use `%LOCALAPPDATA%\Microsoft\WindowsApps\spotify_cli.exe`. Windows app volume, master volume and Spotify Connect levels are separate.
- **SignalREACH** — use a compatible [REACH installation](https://github.com/falabellamichael/SignalR.E.A.C.H) providing the modules below under `%LOCALAPPDATA%\SignalREACH\accounts-service\service`. Check their presence with the inventory script. A public desktop checkout alone may lack these modules.
- **Web** — `web-tool.mjs` must export `executeWebTool`. [MapleWeb.mjs](https://github.com/falabellamichael/MapleBar/blob/main/native/MapleWeb.mjs) supplies a bounded public HTTP/HTTPS reader. A linked page may require a browser if it needs cookies, login or JavaScript. Weather lookups send the requested city and coordinates to Open-Meteo.
- **Discord** — the service must supply `discord-tool.mjs` and `discord-chat.mjs`. Configure your bot and its permissions through REACH. Disable the competing Studio chat listener and close Maple. In your own `%LOCALAPPDATA%\MapleBar\preferences.json` preserve existing fields and set `DiscordOwnerId` to your Discord user ID and `DiscordBotId` to the paired bot’s application ID, both as quoted decimal strings. Keep `DiscordReplies` false until the IDs have been checked. Never put a bot token in Maple preferences.
- Reopen Maple, select your model and enable **Discord replies** in Connections. The listener accepts the designated owner’s direct messages or explicit bot mentions. Try `!status`, `!new`, `!search topic` or `!fetch https://example.com/`. If the bot is already active in Studio, turn off one listener. The [adapter](https://github.com/falabellamichael/MapleBar/blob/main/native/MapleDiscord.mjs) checks the binding and the Studio setting.

### PC tools, review and privacy

**Nemotron greetings.** Maple skips the tool catalog for recognized short greetings, even with repeated spaces or tabs. Your message text is preserved. Open **Details → Tools offered** to see how many tool definitions Maple included. The conversation counter tracks tool requests separately.

**Check the tool card.** Maple shows the requested tool and its status. For a recognized action, a chat message alone cannot mark the tool as completed. If Nemotron stops at a plan before calling a tool, Maple can request a corrected proposal once. When Maple narrows that retry to a tool that could make changes, it asks you to check the arguments, even in YOLO mode. If the tool already ran, open **Tool details** to see its result before repeating the request.

**Keep manual review on while setting up.** Check the proposed action, destination and data. File, Page and Paste can put private material into your draft. Sending it shares it with the chosen provider. Requests may use your subscription or incur charges. Save any conversation you want before quitting.

The optional **YOLO** setting automatically approves tool requests and returns results to the model. This can run PowerShell as your Windows user, read clipboard data, send messages or modify files and calendar entries. Leave it off around untrusted content. Stop cancels ongoing work but cannot reverse an action already completed. The standard installer starts no bot, benchmark or hardware tuning operation on a fresh profile.

The Radeon helper uses the installed driver. Open **PC tools → Hardware tuning** for status. **Check** validates an input. Applying or resetting tuning changes driver settings. RAM targets are for manual review in the appropriate hardware utility. No tuning is required to use Maple.

For the optional GPU benchmark, review [Install-Benchmark.ps1](Install-Benchmark.ps1) and run `.\Install-Benchmark.ps1` in PowerShell 7. It downloads the pinned [clpeak 3.1.1](https://github.com/krrishnarraj/clpeak/releases/tag/3.1.1) x64 package and checks the executable and license hashes. Run the workload separately under **Hardware tuning → Radeon → Run benchmark**. **Last GPU benchmark** reads saved results without starting another run. Reports under `%LOCALAPPDATA%\MapleBar\Benchmarks` can include local paths and hardware details.

In Maple AI, **run a PC benchmark** requests the same short Vulkan test on a supported Radeon RX 6750 XT. It measures GPU compute and video memory bandwidth only. The score stays local. With YOLO enabled, the command starts the test immediately.

## Troubleshooting

| Symptom | Check first |
| --- | --- |
| Maple opens but there is no side panel | Enable **Sidebar**. Click the sparkle and pin it. For sign-in, check **Win + R → shell:startup** for one Maple Bar shortcut only. |
| Windows remains dark with a light Maple theme | Check whether `SyncWindowsColors` is disabled. With sync enabled, select the theme again and check **Settings → Personalization → Colors**. Both modes should be light. |
| Windhawk stays on sunset | Check the installed helper, **enabled** Taskbar Styler, Blob selection, the full preset and the task result. Reselect the theme. Stock Blob and portable Windhawk need extra attention. |
| Only one surface fails to match | Check whether that mod is enabled, whether a custom slot conflicts and whether the running Windows version still exposes that control. Restart only the affected application first. |
| RustyFiles stays unchanged | Verify the portable marker, exact profile layout, the DWORD and theme folder. An existing edited `theme.toml` is preserved. Check `session.log` for a skipped layout or competing writer. |
| Pinned Maple overlaps maximized apps | Confirm which shell owns the work area. With RustyFiles, check the variable in a new sign-in session. Avoid simultaneous dock reservations. |
| Model list is empty | Refresh the chosen provider. Check service availability, Node location, bridge health, CLI sign-in and subscription in that order. Cohere can work independently. |
| A tool is missing | Check `.\connections\Check-Maple.ps1`. Refresh the provider’s tool catalog. Only a configured adapter can provide the tool. |
| A graph shows a dash | Allow counters to warm up. Some drivers and remote desktops do not expose every reading. |
| Installer reports a different copy | Quit Maple and use that copy’s original installer. Preserve your profile and optional benchmark directory. |

## Restore or remove

1. Save chat text. **Quit Maple Bar** from its top-left menu to release the reserved desktop edges. Settings, local notes and saved keys live separately in `%LOCALAPPDATA%\MapleBar`. Keep backups private. Windows-protected files are tied to the user.
2. To stop an integration, set its switch to `0` using the same DWORD command as above. To disable all three, run the following as your normal Windows user.

```powershell
$maple = 'HKCU:\Software\MapleBar'
if (!(Test-Path $maple)) { New-Item -Path $maple | Out-Null }
foreach ($name in 'SyncWindowsColors','SyncWindhawk','SyncRustyFiles') {
    New-ItemProperty -Path $maple -Name $name -PropertyType DWord -Value 0 -Force | Out-Null
}
```

3. Restore your original Windows and app modes in **Personalization → Colors**. Restore each Windhawk mod’s saved JSON and any Search script. Return the island colors to their previous values. If desired, remove the two optional system font installations through Windows Settings.
4. For complete helper removal, open Task Scheduler as administrator, inspect **MapleBar-TaskbarTheme** and confirm its only action is `%ProgramFiles%\MapleBarTaskbar\MapleTaskbar.exe`. Disable it, wait until idle, then delete that task and just that verified helper executable. Remove its directory only if empty. Leave other tasks and Windhawk settings alone.
5. For RustyFiles, choose your old palette and backdrop. If needed, compare the backup and restore only the appearance values while RustyFiles is not writing settings. Keep newer pins and unrelated changes. If you set the work-area variable, restore its recorded user value. If it was originally absent, use `[Environment]::SetEnvironmentVariable('RUSTYFILES_SET_WORKAREA',$null,'User')` and sign out and in. Do not delete the portable profile.
6. For removal or a version change, launch the **same installer** you used, select **Remove**, then confirm. The installer verifies its files and preserves unrelated files and preferences. If the optional `Benchmark` directory or any other files remain inside the program folder, move them somewhere safe before installing another edition. A new setup refuses to overwrite an unrelated directory. Install the new edition and re-enable only the switches you want.
7. Optional bridges, external accounts and subscriptions are separate. Use **Forget saved key** before uninstalling if you want to remove Maple’s saved Cohere key. Environment-supplied keys and third-party sign-ins are managed separately.

## Build from source

For the native app, follow the [Blood build and verification instructions](blood/README.md#build-and-verify). The following commands build the classic .NET edition.

Use Windows x64, PowerShell 7 and the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). A source build can run without the optional native Radeon helper.

```powershell
git clone https://github.com/falabellamichael/MapleBar.git
Set-Location MapleBar
dotnet build .\MapleBar.csproj -c Release
```

The entry point is `bin\Release\net10.0-windows\MapleBar.exe`. The same first-launch color behavior applies. Keep the published files together. The app is a normal user process. Do not run Maple elevated.

**Optional native helper and release packaging.** Install Visual Studio C++ x64 build tools and the Windows SDK. Clone the official [ADLX source](https://github.com/GPUOpen-LibrariesAndSDKs/ADLX/tree/66557d410ce4c463f5f7106597d94f53dd84bc82) beside MapleBar and pin its revision.

```powershell
git clone https://github.com/GPUOpen-LibrariesAndSDKs/ADLX.git ..\ADLX
git -C ..\ADLX checkout --detach 66557d410ce4c463f5f7106597d94f53dd84bc82
$adlx = (Resolve-Path ..\ADLX).Path
pwsh -NoProfile -File .\native\Build-Gpu.ps1 -SdkRoot $adlx
dotnet build .\MapleBar.csproj -c Release
```

**Build Maple Daily** from its source folder using Node.js. The optional Search preset is generated locally for packaging. No script is installed into Windows by the build.

```powershell
Push-Location .\themes\Windhawk\Maple-Daily
npm.cmd install --no-save --no-package-lock esbuild@0.28.2
node .\build.cjs
Pop-Location
```

**Create both installer ZIPs** from the Git checkout with `.\packaging\Build.ps1 -SdkRoot $adlx`. The script builds the native helper, publishes the app, compiles setup, verifies the payload without installing it and places the archives with `SHA256SUMS.txt` under `artifacts`. The Windows taskbar helper is compiled separately from the shipped C# source to keep elevation optional.

### Test tool routing

Run the slash checks from the repository root after building `checks\Bench.csproj` in Release mode. The first command uses fixtures and temporary files. The second reads the live bridge catalog and substitutes a test executor for every action.

```powershell
$bench = '.\checks\bin\Release\net10.0-windows\Bench.exe'
& $bench --slash "$env:TEMP\Maple-offline"
& $bench --slash-catalog "$env:TEMP\Maple-connected" --dark
```

The optional `--slash-live` switch takes the same output folder argument. It reads PC status, reads Spotify devices, playback and queue, searches for jazz, and sends a one-word editing sample through REACH. It requires configured connectors and may count toward usage.

Build the checks with `dotnet build .\checks\Bench.csproj -c Release`. From the repository root, run `.\checks\bin\Release\net10.0-windows\Bench.exe --nemotron` for offline checks. The suite includes a health check followed by a benchmark request, rejection of false progress reports, and confirmation that a completed action cannot trigger a retry.

With the expanded local bridge running, use `--tool-catalog` to test the registered tools with simulated model replies and actions. The optional `--tool-live` test uses a signed-in REACH account and synthetic action results. To compare a second model, pass its catalog ID after `--tool-live`. These live requests may count toward usage.

## Credits

Maple includes [Maple Mono](Fonts/LICENSE.txt) under the SIL Open Font License and [Lucide](https://github.com/falabellamichael/MapleBar/blob/main/notices/Lucide.txt) icon geometry. The AMD integration uses the [ADLX SDK](https://github.com/GPUOpen-LibrariesAndSDKs/ADLX). See the bundled notices for third-party terms. Windhawk, the individual mods, RustyFiles, PowerToys, Vivaldi and the connected services are independent projects. The illustrations and screenshots show Maple’s built-in themes and sample data.
