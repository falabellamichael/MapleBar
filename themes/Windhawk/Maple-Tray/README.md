# Maple Tray Contrast

Use this optional mod on Windows 11 x64 if a black or white app notification icon disappears against the taskbar. Windows controls themed Start and taskbar buttons separately. RustyFiles has its own dock repair.

This is a standalone GPL-3.0-only adaptation of StillDialing’s [Adaptive Tray Contrast 0.3.16](https://windhawk.net/mods/adaptive-tray-contrast). It uses Windows system color mode and reads only the app icon image. It skips colored marks, multi-tone artwork and solid tiles. It leaves the clock, network, battery, volume, input indicator and taskbar buttons to Windows and your styles. The original mod changes other surfaces too. Use only one at a time.

## Optional installation

1. Review `maple-tray-contrast.wh.cpp` and `COPYING`. Windhawk runs the mod inside Explorer. The regular Maple installer and color helper leave it disabled unless you install and enable it separately.
2. In Windhawk with development tools installed, choose **Create a New Mod**. Replace the new template with the complete contents of `maple-tray-contrast.wh.cpp`. Save, compile and enable the local mod. Leave your other Windhawk settings in place.
3. Switch Maple from Pepsi Light to Tokyo Night and back. With Windows color sync enabled, look for a dark monochrome notification icon on Pepsi Light and a light one on Tokyo Night. Verify that colored icons, badges, the clock and the volume icon keep their colors. A hidden or incompatible tray image may remain unchanged.

To undo, disable **Maple Tray Contrast** in Windhawk. The mod removes its tints and keeps the original images. A Windows update can change the tray layout. If the mod fails to load, leave it disabled until there is a compatible update.

The included source is a modified work dated December 28, 2026. The [upstream source](https://github.com/ramensoftware/windhawk-mods/blob/main/mods/adaptive-tray-contrast.wh.cpp) is by StillDialing. The taskbar host lookup credits m417z. This independent mod is distributed under the GNU General Public License version 3, without warranty. See `COPYING` for the license.
