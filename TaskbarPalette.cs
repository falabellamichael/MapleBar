// Compiled into Maple for readback and, with TASKBAR_HELPER, as a standalone
// .NET Framework executable. The elevated program accepts no command line.
using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace MapleBar
{
    internal static class TaskbarPalette
    {
        internal const string ModPath = @"SOFTWARE\Windhawk\Engine\Mods\windows-11-taskbar-styler";
        internal const string RequestPath = @"Software\MapleBar";
        internal const string Selector = "TaskbarTheme";
        const string FrameTarget = "controlStyles[14].target";
        const string FrameStyle = "controlStyles[14].styles[0]";
        const string Frames = "Taskbar.TaskbarFrame, SystemTray.SystemTrayFrame";
        static readonly string[] Roles = { "Dawn", "Middle", "Dusk", "Active", "Clock", "Date", "Signal", "Progress" };

        internal static Dictionary<string,string> Values(string name)
        {
            string colors;
            bool dark;
            switch (name)
            {
                case "MapleSunset": colors = "F5FFECDD F5FFFAF3 F5FFE6E1 FFBE8D 862E08 603739 993C12 D2541F"; dark = false; break;
                case "MapleDusk":   colors = "F5422837 F52B202B F534222F 69384A FFB26D E2BDAD FFAF63 FF929A"; dark = true;  break;
                case "SakuraLight": colors = "FAFCE4EE FAFFFFFF FAFCF6F9 F4C5DC A51C50 605560 A51C50 B42E61"; dark = false; break;
                case "SakuraDark":  colors = "FA070707 FA191919 FA070707 343434 FFFFFF C9C9C9 FFFFFF DADADA"; dark = true;  break;
                case "TokyoNight":  colors = "F517183F F510112C F5222052 494981 58E5FF B6BAEC FF80BC 63F3D9"; dark = true;  break;
                case "PepsiLight":  colors = "F5D8ECFF F5F6FBFF F5DBEEFF A7D1FF 0649AB 38557A C81840 0758B7"; dark = false; break;
                case "CocaColaDark":colors = "F533111B F5180D12 F53D101D 6D1F2F FF777D E3B6B9 FFA47A FF6465"; dark = true;  break;
                case "IcedCappLight":colors = "F5F6EDDD FFFFFFFF F5F6EDDD EBD2AB 7A5C35 6B5C49 136963 866237"; dark = false; break;
                case "EspressoDark":colors = "F539241B F51D1511 F53B2519 64412D F7B56B DEBA96 97D5BD FFB56C"; dark = true;  break;
                case "LemonadeLight":colors = "F5FEF08A FFFEFCE8 F5FEF08A F6DA51 713F12 704400 166534 895600"; dark = false; break;
                case "PoisonDartFrog":colors = "FA05202B FF040A10 FA071C28 124350 00F0FF 80DEEA 39FF14 FFE600"; dark = true; break;
                default: throw new ArgumentOutOfRangeException("name");
            }
            var hex = colors.Split(' ');
            var values = new Dictionary<string,string>();
            // Both resource variants must follow Maple, even if Windows changes mode.
            for (int i = 0; i < Roles.Length; i++)
            {
                string role = "Maple" + Roles[i];
                values["themeResourceVariables[" + (2*i) + "]"] = role + "@Light=#" + hex[i];
                values["themeResourceVariables[" + (2*i+1) + "]"] = role + "@Dark=#" + hex[i];
            }
            values[FrameTarget] = Frames;
            values[FrameStyle] = dark ? "RequestedTheme=2" : "RequestedTheme=1";
            return values;
        }

        internal static bool Matches(RegistryKey settings, Dictionary<string,string> values)
        {
            foreach (var item in values)
                if ((settings.GetValue(item.Key) as string) != item.Value) return false;
            return true;
        }

#if TASKBAR_HELPER
        // A different layout, reordered resources or a custom rule at index 14
        // belong to the user. Refuse the whole change before writing anything.
        static bool Compatible(RegistryKey settings, Dictionary<string,string> values)
        {
            if (settings.GetValue("theme") as string != "Blob") return false;
            var target = settings.GetValue(FrameTarget);
            var style = settings.GetValue(FrameStyle);
            if (target != null || style != null)
            {
                if (target as string != Frames ||
                    (style as string != "RequestedTheme=1" && style as string != "RequestedTheme=2")) return false;
            }
            else if (settings.GetValue("controlStyles[13].target") == null ||
                     settings.GetValue("controlStyles[14].styles[1]") != null) return false;
            foreach (var item in values)
            {
                if (item.Key == FrameTarget || item.Key == FrameStyle) continue;
                string prefix = item.Value.Substring(0, item.Value.IndexOf('#') + 1);
                var old = settings.GetValue(item.Key) as string;
                if (old == null || settings.GetValueKind(item.Key) != RegistryValueKind.String ||
                    !old.StartsWith(prefix, StringComparison.Ordinal)) return false;
            }
            return true;
        }

        internal static int Apply(RegistryKey mod, string choice)
        {
            var values = Values(choice);
            if (mod == null || !object.Equals(mod.GetValue("Disabled"), 0) ||
                !(mod.GetValue("SettingsChangeTime") is int)) return 2;
            using (var settings = mod.OpenSubKey("Settings", true))
            {
                if (settings == null || !Compatible(settings, values)) return 3;
                if (Matches(settings, values)) return 0;
                var previous = new Dictionary<string,string>();
                try
                {
                    foreach (var item in values)
                    {
                        var old = settings.GetValue(item.Key) as string;
                        if (old == item.Value) continue;
                        previous[item.Key] = old;
                        settings.SetValue(item.Key, item.Value, RegistryValueKind.String);
                    }
                    if (!Matches(settings, values)) throw new InvalidOperationException();
                    // Notify Windhawk once, including switches in the same second.
                    int stamp = (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() & 0x7fffffff);
                    if (stamp == (int)mod.GetValue("SettingsChangeTime")) stamp ^= 1;
                    mod.SetValue("SettingsChangeTime", stamp, RegistryValueKind.DWord);
                    return 0;
                }
                catch
                {
                    foreach (var item in previous)
                        if (item.Value == null) settings.DeleteValue(item.Key, false);
                        else settings.SetValue(item.Key, item.Value, RegistryValueKind.String);
                    throw;
                }
            }
        }

        static int Main()
        {
            try
            {
                using (var request = Registry.CurrentUser.OpenSubKey(RequestPath))
                {
                    if (request == null || request.GetValueKind(Selector) != RegistryValueKind.String) return 1;
                    string choice = request.GetValue(Selector) as string;
                    return WindhawkPalette.ApplyAll(Registry.LocalMachine, choice);
                }
            }
            catch (ArgumentOutOfRangeException) { return 1; }
            catch (Exception) { return 4; }
        }
#endif
    }
}
