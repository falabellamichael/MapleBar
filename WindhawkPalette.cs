// Compiled into Maple for readback and, with TASKBAR_HELPER, into the
// standalone elevated .NET Framework 4.x executable (C# 5 syntax required).
#if !TASKBAR_HELPER
#pragma warning disable 8600, 8603, 8604, 8618, 8625
#endif
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;

namespace MapleBar
{
    internal static class WindhawkPalette
    {
        internal const string ModsRoot = @"SOFTWARE\Windhawk\Engine\Mods";
        internal const string WritableRoot = @"SOFTWARE\Windhawk\Engine\ModsWritable";

        internal const string TaskbarMod = "windows-11-taskbar-styler";
        internal const string ExplorerMod = "windows-11-file-explorer-styler";
        internal const string NotificationMod = "windows-11-notification-center-styler";
        internal const string StartMenuMod = "windows-11-start-menu-styler";
        internal const string DynamicIslandMod = "dynamic-island-for-windows";
        internal const string MacIslandMod = "mac-island-dock";

        const int DynamicIslandCustomThemeIndex = 8;
        const int MacIslandCustomThemeIndex = 7;
        const int MacIslandCalendarTodayCustom = 2;

        // Keep system glyphs on the clock's contrast-tested color even when
        // Windows itself stays dark. Leave app icons and battery overlays alone.
        const string TrayGlyphTarget = "SystemTray.TextIconContent > Grid > SystemTray.AdaptiveTextBlock#Base > TextBlock, SystemTray.BatteryIconContent > Grid#ContainerGrid > StackPanel > TextBlock, SystemTray.BatteryIconContent > Grid#ContainerGrid > StackPanel > Grid > TextBlock[1], SystemTray.AdaptiveTextBlock#LanguageInnerTextBlock > TextBlock#InnerTextBlock";
        const string TrayGlyphInk = "Foreground:=<SolidColorBrush Color=\"{ThemeResource MapleClock}\"/>";

        // Taskbar Styler Alt+Tab targets
        const string AltTabListTarget = "WindowsInternal.ComposableShell.Experiences.Switcher.AltTab > Grid#ModalRootGrid > Border#BackgroundElement > WindowsInternal.ComposableShell.Experiences.Switcher.SwitchItemList";
        const string AltTabItemBorderTarget = "WindowsInternal.ComposableShell.Experiences.Switcher.AltTab > * > WindowsInternal.ComposableShell.Experiences.Switcher.SwitchItemListViewItem > Grid#Root@CommonStates > Border#BackgroundBorder";
        const string AltTabItemTarget = "WindowsInternal.ComposableShell.Experiences.Switcher.AltTab > * > WindowsInternal.ComposableShell.Experiences.Switcher.SwitchItemListViewItem";

        // File Explorer Styler targets
        const string ExplorerNavTarget = "Grid#NavigationBarControlGrid";
        const string ExplorerAddressTarget = "FileExplorerExtensions.AddressBarControl > Grid#PART_LayoutRoot";
        const string ExplorerCmdBarTarget = "FileExplorerExtensions.CommandBarControl_Wave1 > Grid, Grid#CommandBarControlRootGrid";
        const string ExplorerOverflowTarget = "CommandBarOverflowPresenter#SecondaryItemsControl > Grid#LayoutRoot";
        const string ExplorerFlyoutTarget = "Microsoft.UI.Xaml.Controls.Primitives.CommandBarFlyoutCommandBar > Grid#LayoutRoot > Grid#OuterContentRoot > Grid#ContentRoot > Grid#PrimaryItemsRoot";
        const string MenuFlyoutTarget = "MenuFlyoutPresenter";
        const string ExplorerTabTarget = "Grid#TabContainerGrid, TabViewItem > Grid#LayoutRoot";

        // Notification Center Styler targets
        const string NotifMainTarget = "Grid#NotificationCenterGrid, Grid#CalendarCenterGrid, Grid#ControlCenterRegion, Grid#MediaTransportControlsRegion";
        const string NotifToastTarget = "Border#ToastBackgroundBorder, Border#ToastBackgroundBorder2";
        // Toast backgrounds are siblings of the content. Windows can stay dark
        // while Maple is light, so theme the actual popup and saved cards too.
        const string NotifContentTarget = "ActionCenter.ToastCenterView, ActionCenter.FlexibleToastView, ActionCenter.ToastContentView, ActionCenter.NotificationContentView, Grid#ToastPeekRegion, Grid#ToastContentGrid, Grid#ToastTitleBar";
        const string NotifTextTarget = "TextBlock#SenderName, StackPanel#MainContent > TextBlock#Title2, StackPanel#MainContent > TextBlock#MessageText, StackPanel#MainContent > TextBlock#MessageText2, TextBlock#Attribution, TextBlock#SubgroupTitleText, StackPanel#TextContentPanel > TextBlock";
        const string NotifGlyphTarget = "Button#SettingsButton > Grid > Border#Border > ContentPresenter#ContentPresenter > TextBlock, Button#DismissButton > Grid > Border#Border > ContentPresenter#ContentPresenter > TextBlock, TextBlock#ExpandGlyph";
        const string ShellInk = "Foreground:=<SolidColorBrush Color=\"{ThemeResource MapleShellInk}\"/>";
        const string NotifIconFont = "FontFamily=Segoe Fluent Icons";

        // Start Menu Styler targets
        const string StartBorderTarget = "Border#AcrylicBorder, Border#AppBorder, Border#AccentAppBorder";
        const string StartRootTarget = "StartDocked.StartSizingFrame, StartMenu.StartInnerFrame, StartDocked.LauncherFrame, Cortana.UI.Views.TaskbarSearchPage, Grid#RootGrid";
        // Search renders its list and toolbar in WebView2, outside Start's XAML
        // and outside the Maple Daily shadow root. Leave app artwork untouched.
        const string SearchText = "#root:not(.fileExplorer) :is(#qfContainer, #groups, #scopesHeader, .groupHeader, .suggestion, .suggContainer, .cortanaFontIcon, button, [role=button], [role=tab]), #root:not(.fileExplorer) :is(#qfContainer, #groups, #scopesHeader, .suggestion, .suggContainer, button, [role=button], [role=tab]) :not(img, svg, path), #root.zeroInput19H1 :is(.title, .details, .metadata, .iconContent, .groupTitle)";
        const string SearchGlyph = "#root:not(.fileExplorer) :is(.cortanaFontIcon, .iconContent, button, [role=button]) svg:not([fill=none])";
        const string SearchHover = "#root:not(.fileExplorer) :is(.suggContainer, .suggestion, button, [role=button]):is(:hover, :focus-visible, [aria-selected=true])";

        // Maple Daily (Windows Search WebView2) markers
        const string DailySignature = "var me=\"maple-daily-v1:\",P=\"maple-daily-search\"";
        const string DailyCssStart = "var pe=`";
        const string DailyCssEnd = "`;var fe=\"";
        const string DailySvgEnd = "\";var me=\"maple-daily-v1:\"";
        const string DailyDarkStart = "m.toggleAttribute(\"dark\",";
        const string DailyDarkEnd = ");let o=f.classList.contains(\"zeroInput19H1\")";

        internal sealed class Theme
        {
            public string Name;
            public bool Dark;
            public string Surface;
            public string Raised;
            public string Well;
            public string Stroke;
            public string Hover;
            public string Selected;
            public string Text;
            public string Soft;
            public string Accent;
            public string Ink;
            public string Inverse;
            public string Track;
            public string Signal;
            public string FocusSecondary;
            public string IslandBg;
            public string IslandIcon;
            public string Gold;
            public string BannerInk;
            public string BannerBtnBg;
            public string BannerBtnBorder;
            public string BannerBtnHover;
            public string BannerShadow;
            public string Sky0;
            public string Sky1;
            public string Sky2;
            public string Mist;
            public string SunHalo;
            public string SunCore;
            public string Ridge0;
            public string Ridge1;
            public string Ridge2;
            public string Ridge3;
            public string Birds;
        }

        internal static readonly string[] ThemeNames =
        {
            "MapleSunset", "MapleDusk", "SakuraLight", "SakuraDark",
            "TokyoNight", "PepsiLight", "CocaColaDark", "IcedCappLight", "EspressoDark",
            "LemonadeLight", "PoisonDartFrog"
        };

        internal static Theme GetTheme(string name)
        {
            switch (name)
            {
                case "MapleSunset":
                    return new Theme
                    {
                        Name = name, Dark = false,
                        Surface = "FFF8EE", Raised = "FFFDF9", Well = "FFF1E1", Stroke = "E5B99C",
                        Hover = "FFE6D0", Selected = "FFD4AE", Text = "38222A", Soft = "75463B",
                        Accent = "A73911", Ink = "802B0B", Inverse = "FFF9F2", Track = "EBD1BA",
                        Signal = "993C12", FocusSecondary = "602C19",
                        IslandBg = "FFF8EE", IslandIcon = "A73911", Gold = "955205",
                        BannerInk = "542C22", BannerBtnBg = "FFF7E7DB", BannerBtnBorder = "FFF7D999",
                        BannerBtnHover = "FFFFFF", BannerShadow = "50201312",
                        Sky0 = "FFEEDC", Sky1 = "FFD7AC", Sky2 = "FD9A76", Mist = "FFEEDC",
                        SunHalo = "FFE2AE", SunCore = "FFF1C4",
                        Ridge0 = "EE9671", Ridge1 = "C06656", Ridge2 = "8B4954", Ridge3 = "57374A", Birds = "774239"
                    };
                case "MapleDusk":
                    return new Theme
                    {
                        Name = name, Dark = true,
                        Surface = "2B202B", Raised = "382938", Well = "382632", Stroke = "735062",
                        Hover = "4F3342", Selected = "69384A", Text = "FFF1DE", Soft = "E2BDAD",
                        Accent = "FFB26D", Ink = "FFC18E", Inverse = "2B1620", Track = "4A343F",
                        Signal = "FFAF63", FocusSecondary = "3D2330",
                        IslandBg = "2B202B", IslandIcon = "FFB26D", Gold = "FFD290",
                        BannerInk = "FFF1DE", BannerBtnBg = "2B202BD4", BannerBtnBorder = "FFB26D66",
                        BannerBtnHover = "4F3342", BannerShadow = "00000044",
                        Sky0 = "2B202B", Sky1 = "422837", Sky2 = "6E3A4C", Mist = "2B202B",
                        SunHalo = "FFB26D", SunCore = "FFE1B0",
                        Ridge0 = "8A4F60", Ridge1 = "6B384C", Ridge2 = "4B273A", Ridge3 = "311C2A", Birds = "E2BDAD"
                    };
                case "SakuraLight":
                    return new Theme
                    {
                        Name = name, Dark = false,
                        Surface = "FFFFFF", Raised = "FFF8FB", Well = "FCF6F9", Stroke = "E2D6DF",
                        Hover = "FCE4EE", Selected = "F4C5DC", Text = "221D29", Soft = "605560",
                        Accent = "A51C50", Ink = "8F1644", Inverse = "FFFFFF", Track = "EADAE3",
                        Signal = "B42E61", FocusSecondary = "6F193B",
                        IslandBg = "FFFFFF", IslandIcon = "A51C50", Gold = "7F3460",
                        BannerInk = "401427", BannerBtnBg = "FFFFFFDF", BannerBtnBorder = "E2C4D2AA",
                        BannerBtnHover = "FFFFFF", BannerShadow = "6A1E3E14",
                        Sky0 = "FFFFFF", Sky1 = "FCE4EE", Sky2 = "F4B6D0", Mist = "FFFFFF",
                        SunHalo = "F8CEE0", SunCore = "FFF5F9",
                        Ridge0 = "EFA9C6", Ridge1 = "C97498", Ridge2 = "8A4D6D", Ridge3 = "56374B", Birds = "7F3460"
                    };
                case "SakuraDark":
                    return new Theme
                    {
                        Name = name, Dark = true,
                        Surface = "070707", Raised = "191919", Well = "191919", Stroke = "535353",
                        Hover = "2C2C2C", Selected = "3A3A3A", Text = "FFFFFF", Soft = "C9C9C9",
                        Accent = "FFFFFF", Ink = "FFFFFF", Inverse = "070707", Track = "343434",
                        Signal = "DADADA", FocusSecondary = "343434",
                        IslandBg = "070707", IslandIcon = "FFFFFF", Gold = "E3E3E3",
                        BannerInk = "FFFFFF", BannerBtnBg = "191919DA", BannerBtnBorder = "FFFFFF55",
                        BannerBtnHover = "343434", BannerShadow = "00000066",
                        Sky0 = "070707", Sky1 = "191919", Sky2 = "343434", Mist = "070707",
                        SunHalo = "DADADA", SunCore = "FFFFFF",
                        Ridge0 = "6A6A6A", Ridge1 = "4A4A4A", Ridge2 = "2F2F2F", Ridge3 = "1C1C1C", Birds = "C9C9C9"
                    };
                case "TokyoNight":
                    return new Theme
                    {
                        Name = name, Dark = true,
                        Surface = "10112C", Raised = "1C1D42", Well = "1C1D42", Stroke = "494981",
                        Hover = "2D2E60", Selected = "494981", Text = "F3F3FF", Soft = "B6BAEC",
                        Accent = "B9ABFF", Ink = "58E5FF", Inverse = "10112C", Track = "2F3060",
                        Signal = "FF80BC", FocusSecondary = "222052",
                        IslandBg = "10112C", IslandIcon = "58E5FF", Gold = "63F3D9",
                        BannerInk = "F3F3FF", BannerBtnBg = "10112CD8", BannerBtnBorder = "58E5FF66",
                        BannerBtnHover = "2D2E60", BannerShadow = "00000055",
                        Sky0 = "10112C", Sky1 = "1D1D4C", Sky2 = "5A3378", Mist = "10112C",
                        SunHalo = "FF80BC", SunCore = "63F3D9",
                        Ridge0 = "534B9E", Ridge1 = "3C3174", Ridge2 = "262052", Ridge3 = "17163B", Birds = "B6BAEC"
                    };
                case "PepsiLight":
                    return new Theme
                    {
                        Name = name, Dark = false,
                        Surface = "F6FBFF", Raised = "FFFFFF", Well = "EAF5FF", Stroke = "9EC5E8",
                        Hover = "D9ECFF", Selected = "B4D8FF", Text = "071D47", Soft = "38557A",
                        Accent = "0649AB", Ink = "053C8F", Inverse = "F6FBFF", Track = "C7DEF5",
                        Signal = "C81840", FocusSecondary = "A7D1FF",
                        IslandBg = "F6FBFF", IslandIcon = "0649AB", Gold = "A42A51",
                        BannerInk = "071D47", BannerBtnBg = "FFFFFFDF", BannerBtnBorder = "9EC5E8CC",
                        BannerBtnHover = "FFFFFF", BannerShadow = "0649AB14",
                        Sky0 = "F6FBFF", Sky1 = "D8ECFF", Sky2 = "8CC2F5", Mist = "F6FBFF",
                        SunHalo = "FFFFFF", SunCore = "FFF6D6",
                        Ridge0 = "78B2EB", Ridge1 = "3C78C8", Ridge2 = "1D4E9E", Ridge3 = "102E63", Birds = "38557A"
                    };
                case "CocaColaDark":
                    return new Theme
                    {
                        Name = name, Dark = true,
                        Surface = "180D12", Raised = "2B131B", Well = "2B131B", Stroke = "75313C",
                        Hover = "4D1D29", Selected = "6D1F2F", Text = "FFF3EB", Soft = "E3B6B9",
                        Accent = "FF6A71", Ink = "FF8C91", Inverse = "180D12", Track = "481F29",
                        Signal = "FFA47A", FocusSecondary = "3D101D",
                        IslandBg = "180D12", IslandIcon = "FF777D", Gold = "FFCF69",
                        BannerInk = "FFF3EB", BannerBtnBg = "180D12D8", BannerBtnBorder = "FF6A7166",
                        BannerBtnHover = "4D1D29", BannerShadow = "00000055",
                        Sky0 = "180D12", Sky1 = "3D101D", Sky2 = "8E1D33", Mist = "180D12",
                        SunHalo = "FF6465", SunCore = "FFDEAE",
                        Ridge0 = "9B2B41", Ridge1 = "721D2E", Ridge2 = "4B1420", Ridge3 = "2B0E15", Birds = "E3B6B9"
                    };
                case "IcedCappLight":
                    return new Theme
                    {
                        Name = name, Dark = false,
                        Surface = "FFFFFF", Raised = "FCF9F4", Well = "F6EDDD", Stroke = "DECCB1",
                        Hover = "F3E7D3", Selected = "EBD2AB", Text = "3B3227", Soft = "6B5C49",
                        Accent = "7A5C35", Ink = "684C29", Inverse = "FFFFFF", Track = "E6D7C0",
                        Signal = "136963", FocusSecondary = "EBD2AB",
                        IslandBg = "FFFFFF", IslandIcon = "7A5C35", Gold = "136963",
                        BannerInk = "3B3227", BannerBtnBg = "FFFFFFDF", BannerBtnBorder = "DECCB1CC",
                        BannerBtnHover = "FFFFFF", BannerShadow = "3B322714",
                        Sky0 = "FFFFFF", Sky1 = "F6EDDD", Sky2 = "DEC39B", Mist = "FFFFFF",
                        SunHalo = "F6E7C8", SunCore = "FFFBF0",
                        Ridge0 = "C9AD86", Ridge1 = "9D7E57", Ridge2 = "6F5538", Ridge3 = "473726", Birds = "6B5C49"
                    };
                case "LemonadeLight":
                    return new Theme
                    {
                        Name = name, Dark = false,
                        Surface = "FEFCE8", Raised = "FFFBEB", Well = "FEF9C3", Stroke = "E2C846",
                        Hover = "FEF08A", Selected = "F6DA51", Text = "181514", Soft = "713F12",
                        Accent = "895600", Ink = "713F12", Inverse = "FFFFFF", Track = "F1DF8B",
                        Signal = "047158", FocusSecondary = "FEF08A",
                        IslandBg = "FEFCE8", IslandIcon = "895600", Gold = "166534",
                        BannerInk = "422006", BannerBtnBg = "FFFBEBE6", BannerBtnBorder = "CA8A0480",
                        BannerBtnHover = "FEF08A", BannerShadow = "713F1215",
                        Sky0 = "FFFDE6", Sky1 = "FFF7A7", Sky2 = "FFD645", Mist = "FFFBEA",
                        SunHalo = "FFE550", SunCore = "FFFFF5",
                        Ridge0 = "CEDC74", Ridge1 = "95BF5C", Ridge2 = "358F69", Ridge3 = "09645C", Birds = "713F12"
                    };
                case "PoisonDartFrog":
                    return new Theme
                    {
                        Name = name, Dark = true,
                        Surface = "040A10", Raised = "07131D", Well = "0A1C29", Stroke = "205267",
                        Hover = "0C2939", Selected = "124350", Text = "E0F7FA", Soft = "80BAC8",
                        Accent = "00F0FF", Ink = "80DEEA", Inverse = "040A10", Track = "12323D",
                        Signal = "39FF14", FocusSecondary = "0C1F2E",
                        IslandBg = "040A10", IslandIcon = "00F0FF", Gold = "FFE600",
                        BannerInk = "E0F7FA", BannerBtnBg = "040A10D8", BannerBtnBorder = "00F0FF66",
                        BannerBtnHover = "0C2939", BannerShadow = "00000066",
                        Sky0 = "02060A", Sky1 = "073343", Sky2 = "0B918C", Mist = "07131D",
                        SunHalo = "00F0FF", SunCore = "D0FFEB",
                        Ridge0 = "157574", Ridge1 = "025B51", Ridge2 = "063135", Ridge3 = "03121D", Birds = "C3FF67"
                    };
                case "EspressoDark":
                    return new Theme
                    {
                        Name = name, Dark = true,
                        Surface = "1D1511", Raised = "30211A", Well = "30211A", Stroke = "70503B",
                        Hover = "493126", Selected = "64412D", Text = "FFF0DA", Soft = "DEBA96",
                        Accent = "F7B56B", Ink = "FFB56C", Inverse = "1D1511", Track = "4A3327",
                        Signal = "97D5BD", FocusSecondary = "3B2519",
                        IslandBg = "1D1511", IslandIcon = "F7B56B", Gold = "FFDD8E",
                        BannerInk = "FFF0DA", BannerBtnBg = "1D1511D8", BannerBtnBorder = "F7B56B66",
                        BannerBtnHover = "493126", BannerShadow = "00000055",
                        Sky0 = "1D1511", Sky1 = "39241B", Sky2 = "6B4129", Mist = "1D1511",
                        SunHalo = "F7B56B", SunCore = "FFE5B4",
                        Ridge0 = "8A5A3C", Ridge1 = "643F29", Ridge2 = "462C1E", Ridge3 = "2D1D14", Birds = "DEBA96"
                    };
                default:
                    throw new ArgumentOutOfRangeException("name");
            }
        }

        internal static string ReqTheme(Theme t) { return t.Dark ? "RequestedTheme=2" : "RequestedTheme=1"; }

        internal static int HexToInt(string hex)
        {
            return Convert.ToInt32(hex, 16) & 0xFFFFFF;
        }

        static void AddPair(Dictionary<string, string> d, int pairIndex, string role, string hex)
        {
            d["themeResourceVariables[" + (2 * pairIndex) + "]"] = role + "@Light=#" + hex;
            d["themeResourceVariables[" + (2 * pairIndex + 1) + "]"] = role + "@Dark=#" + hex;
        }

        internal static Dictionary<string, string> TaskbarValues(string name)
        {
            Theme t = GetTheme(name);
            Dictionary<string, string> v = TaskbarPalette.Values(name);
            AddPair(v, 8, "MapleShellSurface", t.Surface);
            AddPair(v, 9, "MapleShellHover", t.Hover);
            AddPair(v, 10, "MapleShellSelected", t.Selected);
            v["controlStyles[11].styles[2]"] = ReqTheme(t);
            v["controlStyles[12].styles[2]"] = "BorderBrush@PointerOver=#FF" + t.Accent;
            v["controlStyles[12].styles[3]"] = "BorderBrush@Selected=#FF" + t.Accent;
            v["controlStyles[12].styles[4]"] = "BorderBrush@PointerOverSelected=#FF" + t.Accent;
            v["controlStyles[13].styles[0]"] = "FocusVisualPrimaryBrush=#FF" + t.Accent;
            v["controlStyles[13].styles[1]"] = "FocusVisualSecondaryBrush=#FF" + t.FocusSecondary;
            v["controlStyles[15].target"] = TrayGlyphTarget;
            v["controlStyles[15].styles[0]"] = TrayGlyphInk;
            return v;
        }

        internal static Dictionary<string, string> ExplorerValues(string name)
        {
            Theme t = GetTheme(name);
            string rt = ReqTheme(t);
            Dictionary<string, string> v = new Dictionary<string, string>();
            AddPair(v, 0, "MapleShellSurface", t.Surface);
            AddPair(v, 1, "MapleShellRaised", t.Raised);
            AddPair(v, 2, "MapleShellStroke", t.Stroke);
            AddPair(v, 3, "MapleShellHover", t.Hover);
            AddPair(v, 4, "MapleShellSelected", t.Selected);
            v["controlStyles[5].styles[1]"] = rt;
            v["controlStyles[6].styles[4]"] = rt;
            v["controlStyles[9].styles[1]"] = rt;
            v["controlStyles[12].styles[4]"] = rt;
            v["controlStyles[14].styles[4]"] = rt;
            v["controlStyles[17].styles[1]"] = rt;
            v["controlStyles[20].target"] = ExplorerTabTarget;
            v["controlStyles[20].styles[0]"] = rt;
            return v;
        }

        internal static Dictionary<string, string> NotificationValues(string name)
        {
            Theme t = GetTheme(name);
            string rt = ReqTheme(t);
            Dictionary<string, string> v = new Dictionary<string, string>();
            AddPair(v, 0, "MapleShellSurface", t.Surface);
            AddPair(v, 1, "MapleShellRaised", t.Raised);
            AddPair(v, 2, "MapleShellStroke", t.Stroke);
            AddPair(v, 3, "MapleShellHover", t.Hover);
            AddPair(v, 4, "MapleShellSelected", t.Selected);
            AddPair(v, 5, "MapleShellInk", t.Ink);
            AddPair(v, 6, "MapleShellStrong", t.Accent);
            AddPair(v, 7, "MapleShellInverse", t.Inverse);
            AddPair(v, 8, "MapleShellTrack", t.Track);
            v["controlStyles[3].styles[4]"] = rt;
            v["controlStyles[5].styles[4]"] = rt;
            v["controlStyles[10].target"] = NotifContentTarget;
            v["controlStyles[10].styles[0]"] = rt;
            v["controlStyles[11].target"] = NotifTextTarget;
            v["controlStyles[11].styles[0]"] = ShellInk;
            v["controlStyles[12].target"] = NotifGlyphTarget;
            v["controlStyles[12].styles[0]"] = ShellInk;
            v["controlStyles[12].styles[1]"] = NotifIconFont;
            return v;
        }

        internal static Dictionary<string, string> StartMenuValues(string name)
        {
            Theme t = GetTheme(name);
            string rt = ReqTheme(t);
            Dictionary<string, string> v = new Dictionary<string, string>();
            AddPair(v, 0, "MapleShellSurface", t.Surface);
            AddPair(v, 1, "MapleShellRaised", t.Raised);
            AddPair(v, 2, "MapleShellStroke", t.Stroke);
            AddPair(v, 3, "MapleShellHover", t.Hover);
            AddPair(v, 4, "MapleShellSelected", t.Selected);
            AddPair(v, 5, "MapleShellInk", t.Ink);
            // Start may inherit white system text even after RequestedTheme changes.
            // Bind the existing TextBlock rule to the same color as the headings.
            v["controlStyles[0].styles[1]"] = ShellInk;
            v["controlStyles[17].target"] = "FontIcon, SymbolIcon";
            v["controlStyles[17].styles[0]"] = ShellInk;
            v["webContentStyles[0].target"] = SearchText;
            v["webContentStyles[0].styles[0]"] = "color: #" + t.Ink + " !important";
            v["webContentStyles[1].target"] = SearchGlyph;
            v["webContentStyles[1].styles[0]"] = "fill: #" + t.Ink + " !important";
            v["webContentStyles[2].target"] = SearchHover;
            v["webContentStyles[2].styles[0]"] = "background-color: #" + t.Hover + " !important";
            v["controlStyles[4].styles[4]"] = rt;
            v["controlStyles[13].styles[1]"] = rt;
            v["controlStyles[16].target"] = StartRootTarget;
            v["controlStyles[16].styles[0]"] = rt;
            return v;
        }

        internal static Dictionary<string, string> DynamicIslandSettings(string name)
        {
            Theme t = GetTheme(name);
            Dictionary<string, string> v = new Dictionary<string, string>();
            v["Themes.ThemePreset"] = "custom";
            v["Themes.AccentColorMode"] = "custom";
            v["Themes.CustomAccentHex"] = "#" + t.Accent;
            v["Themes.CalendarAccent"] = "red";
            v["Themes.ContourBorderMode"] = "default";
            v["Themes.ContourBorderHex"] = "#" + t.Stroke;
            v["Themes.PillBgColor"] = "#" + t.Surface;
            v["Themes.TextPrimaryColor"] = "#" + t.Text;
            v["Themes.TextSecondaryColor"] = "#" + t.Soft;
            v["Themes.FontFamily"] = "Maple Mono";
            return v;
        }

        internal static Dictionary<string, int> DynamicIslandWritable()
        {
            Dictionary<string, int> v = new Dictionary<string, int>();
            v["ColorThemeV2"] = DynamicIslandCustomThemeIndex;
            return v;
        }

        internal static Dictionary<string, int> MacIslandWritable(string name)
        {
            Theme t = GetTheme(name);
            Dictionary<string, int> v = new Dictionary<string, int>();
            v["islandTheme"] = MacIslandCustomThemeIndex;
            v["islandColorBackground"] = HexToInt(t.IslandBg);
            v["islandColorText"] = HexToInt(t.Text);
            v["islandColorIcons"] = HexToInt(t.IslandIcon);
            v["calendarToday"] = MacIslandCalendarTodayCustom;
            v["calendarTodayColor"] = HexToInt(t.Accent);
            return v;
        }

        internal static string BuildDailyCss(Theme t)
        {
            string scheme = t.Dark ? "dark" : "light";
            string vars =
                "--paper:#" + t.Surface.ToLowerInvariant() + "; " +
                "--ink:#" + t.Text.ToLowerInvariant() + "; " +
                "--quiet:#" + t.Soft.ToLowerInvariant() + "; " +
                "--rule:#" + t.Track.ToLowerInvariant() + "; " +
                "--accent:#" + t.Ink.ToLowerInvariant() + "; " +
                "--hover:#" + t.Hover.ToLowerInvariant() + "; " +
                "--edge:#" + t.Stroke.ToLowerInvariant() + "; " +
                "--chip:#" + t.Well.ToLowerInvariant() + "; " +
                "--gold:#" + t.Gold.ToLowerInvariant() + ";";
            StringBuilder sb = new StringBuilder();
            sb.Append(":host {\n");
            sb.Append("  all:initial;\n");
            sb.Append("  ").Append(vars).Append("\n");
            sb.Append("  --sans:\"Segoe UI Variable Text\",\"Segoe UI\",sans-serif;\n");
            sb.Append("  --mono:\"Maple Mono\",\"Cascadia Mono\",monospace;\n");
            sb.Append("  font:13px/1.3 var(--sans); color:var(--ink); color-scheme:").Append(scheme).Append(";\n");
            sb.Append("}\n");
            sb.Append(":host([dark]){\n");
            sb.Append("  ").Append(vars).Append(" color-scheme:").Append(scheme).Append(";\n");
            sb.Append("}\n");
            sb.Append("* {box-sizing:border-box}\n");
            sb.Append("[hidden]{display:none!important}\n");
            sb.Append("button,a,select {font:inherit;color:inherit;text-decoration:none;outline-offset:-2px}\n");
            sb.Append("button,select{cursor:pointer}\n");
            sb.Append("button {border:0;background:transparent;padding:0 6px;min-height:26px;border-radius:7px}\n");
            sb.Append("button:hover, a:hover {background:var(--hover)}\n");
            sb.Append("button:disabled {opacity:.55;cursor:wait}\n");
            sb.Append(":focus-visible {outline:2px solid var(--accent)}\n");
            sb.Append("#daily {display:flex;flex-direction:column;height:100%;background:var(--paper);border:1px solid var(--edge);border-radius:16px;overflow:hidden;container-type:size;box-shadow:0 3px 14px #").Append(t.BannerShadow.ToLowerInvariant()).Append("}\n");
            sb.Append("#banner {flex:none;display:flex;align-items:center;justify-content:space-between;padding:0 12px 0 16px;min-height:clamp(56px,14cqh,82px);color:#").Append(t.BannerInk.ToLowerInvariant()).Append(";background:#").Append(t.Sky1.ToLowerInvariant()).Append(" center right/cover no-repeat}\n");
            sb.Append("h1,h2,p {margin:0}\n");
            sb.Append("h1 {font:700 19px/1.15 var(--mono);letter-spacing:-.8px}\n");
            sb.Append("#today {font:600 11px/1.45 var(--sans);margin-top:3px;letter-spacing:.45px}\n");
            sb.Append("#hide {color:#").Append(t.BannerInk.ToLowerInvariant()).Append(";background:#").Append(t.BannerBtnBg.ToLowerInvariant()).Append(";border:1px solid #").Append(t.BannerBtnBorder.ToLowerInvariant()).Append(";min-width:26px;font-size:18px;line-height:1}\n");
            sb.Append("#hide:hover {background:#").Append(t.BannerBtnHover.ToLowerInvariant()).Append("}\n");
            sb.Append("#lists {flex:1;min-height:0;overflow:auto;scrollbar-width:thin;padding:0 10px;display:flex;flex-direction:column;overscroll-behavior:contain}\n");
            sb.Append("section {min-height:max-content;flex:1;display:flex;flex-direction:column;padding:5px 0 6px}\n");
            sb.Append("section+section {border-top:1px solid var(--rule)}\n");
            sb.Append(".heading,footer,.line {display:flex;align-items:center;gap:6px}\n");
            sb.Append(".heading {padding:0 3px 0 5px;min-height:31px}\n");
            sb.Append("h2 {flex:1;font:650 14px var(--sans);letter-spacing:-.15px}\n");
            sb.Append(".badge {color:var(--accent);width:19px;display:flex;justify-content:center;align-items:center;font-size:17px}\n");
            sb.Append(".badge svg{display:block;width:19px;height:19px}\n");
            sb.Append(".pager {display:flex;gap:5px;align-items:center;justify-content:center;font:600 11px var(--mono);color:var(--quiet)}\n");
            sb.Append(".pager b {font:17px/1 var(--sans);color:var(--accent)}\n");
            sb.Append(".row {min-height:45px;display:flex;justify-content:center;flex:1;flex-direction:column;gap:3px;padding:4px 7px;cursor:pointer;border-radius:9px}\n");
            sb.Append(".line {justify-content:space-between}\n");
            sb.Append(".name,.note {white-space:nowrap;overflow:hidden;text-overflow:ellipsis}\n");
            sb.Append(".name {font:650 13px/1.36 var(--mono);color:var(--ink);letter-spacing:-.35px}\n");
            sb.Append(".note {font:12px/1.3 var(--sans);color:var(--quiet)}\n");
            sb.Append(".lang {color:var(--accent);font-weight:600}\n");
            sb.Append(".meta {font:500 11px/1.45 var(--mono);color:var(--gold);white-space:nowrap}\n");
            sb.Append(".hf .meta {color:var(--quiet)}\n");
            sb.Append("footer {flex:none;min-height:37px;border-top:1px solid var(--rule);padding:3px 8px}\n");
            sb.Append("#status {flex:1;color:var(--quiet);font-size:11px;padding-left:5px}\n");
            sb.Append("footer button {font:600 12px var(--sans);color:var(--accent)}\n");
            sb.Append("#options {background:var(--chip);border-top:1px solid var(--rule);padding:10px 14px;overflow:auto;flex:none;max-height:44%}\n");
            sb.Append("label {display:grid;grid-template-columns:1fr 1.5fr;gap:12px;align-items:center;font-size:12px;font-weight:600;margin:6px 0}\n");
            sb.Append("select {max-width:100%;width:100%;padding:4px 7px;background:var(--paper);border:1px solid var(--edge);border-radius:6px}\n");
            sb.Append("#info {font-size:11px;color:var(--quiet);margin-top:6px}\n");
            sb.Append("#reopen {background:var(--paper);font:600 12px var(--mono);color:var(--accent);border:1px solid var(--edge);padding:5px 11px;border-radius:18px}\n");
            sb.Append("#reopen:hover{background:var(--hover)}\n");
            sb.Append("@container (height < 480px) {\n");
            sb.Append("  #banner {min-height:50px}\n");
            sb.Append("  .row {min-height:40px;gap:1px;padding:3px 6px}\n");
            sb.Append("  .heading {min-height:27px}\n");
            sb.Append("  section {padding:3px 0}\n");
            sb.Append("  footer{min-height:33px}\n");
            sb.Append("}\n");
            sb.Append("@container (width < 325px) {\n");
            sb.Append("  .name{font-size:12px}\n");
            sb.Append("  #status{font-size:10px}\n");
            sb.Append("  footer{gap:1px}\n");
            sb.Append("  h1{font-size:17px}\n");
            sb.Append("}\n");
            sb.Append("@media (forced-colors:active) { #daily,.row,#reopen{border:1px solid ButtonText} #banner{color:CanvasText} }\n");
            return sb.ToString();
        }

        internal static string BuildDailySvgBase64(Theme t)
        {
            string svg =
                "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"420\" height=\"78\" viewBox=\"0 0 420 78\" preserveAspectRatio=\"xMaxYMid slice\">\n" +
                "  <defs>\n" +
                "    <linearGradient id=\"sky\"><stop stop-color=\"#" + t.Sky0.ToLowerInvariant() + "\"/><stop offset=\".55\" stop-color=\"#" + t.Sky1.ToLowerInvariant() + "\"/><stop offset=\"1\" stop-color=\"#" + t.Sky2.ToLowerInvariant() + "\"/></linearGradient>\n" +
                "    <linearGradient id=\"mist\"><stop stop-color=\"#" + t.Mist.ToLowerInvariant() + "\"/><stop offset=\".3\" stop-color=\"#" + t.Mist.ToLowerInvariant() + "\" stop-opacity=\".95\"/><stop offset=\".68\" stop-color=\"#" + t.Sky1.ToLowerInvariant() + "\" stop-opacity=\"0\"/></linearGradient>\n" +
                "  </defs>\n" +
                "  <path fill=\"url(#sky)\" d=\"M0 0H420V78H0Z\"/>\n" +
                "  <circle cx=\"318\" cy=\"31\" r=\"26\" fill=\"#" + t.SunHalo.ToLowerInvariant() + "\" opacity=\".43\"/>\n" +
                "  <circle cx=\"318\" cy=\"31\" r=\"19\" fill=\"#" + t.SunCore.ToLowerInvariant() + "\"/>\n" +
                "  <path fill=\"#" + t.Ridge0.ToLowerInvariant() + "\" d=\"M145 66L217 35l34 10 18-13 19 8 14-4 21 10 24-15 8 2 32-21 41 16v53H145Z\"/>\n" +
                "  <path fill=\"#" + t.Ridge1.ToLowerInvariant() + "\" d=\"M135 73l83-24 16 3 14-6 16 1 23-7 27 10 14-1 37-18 10 2 21-9 24 10v44H135Z\"/>\n" +
                "  <path fill=\"#" + t.Ridge2.ToLowerInvariant() + "\" d=\"M182 78l69-25 26-3 18 7 19 4 17-5 20-3 37-12 15 1 17-6v42Z\"/>\n" +
                "  <path fill=\"#" + t.Ridge3.ToLowerInvariant() + "\" d=\"M259 78l35-8 37-1 29-8 22-2 22-9 16-3v31Z\"/>\n" +
                "  <path fill=\"none\" stroke=\"#" + t.Birds.ToLowerInvariant() + "\" stroke-width=\"1.5\" stroke-linecap=\"round\" d=\"M241 21q4-1 7 2 1-4 6-5m11 7q3-1 5 1 1-3 4-4m-15-8q3-1 5 1 1-3 5-4\"/>\n" +
                "  <path fill=\"url(#mist)\" d=\"M0 0H420V78H0Z\"/>\n" +
                "</svg>\n";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
        }

        // Returns the themed JS if the existing string is a recognized Maple Daily
        // script; otherwise returns null so custom user scripts are never touched.
        internal static string TryPatchDailyJs(string existing, string name)
        {
            if (string.IsNullOrEmpty(existing)) return null;
            if (existing.IndexOf(DailySignature, StringComparison.Ordinal) < 0) return null;
            int cssStart = existing.IndexOf(DailyCssStart, StringComparison.Ordinal);
            if (cssStart < 0) return null;
            int cssBody = cssStart + DailyCssStart.Length;
            int cssEnd = existing.IndexOf(DailyCssEnd, cssBody, StringComparison.Ordinal);
            if (cssEnd < 0) return null;
            int svgBody = cssEnd + DailyCssEnd.Length;
            int svgEnd = existing.IndexOf(DailySvgEnd, svgBody, StringComparison.Ordinal);
            if (svgEnd < 0) return null;
            int darkStart = existing.IndexOf(DailyDarkStart, svgEnd, StringComparison.Ordinal);
            if (darkStart < 0) return null;
            int darkBody = darkStart + DailyDarkStart.Length;
            int darkEnd = existing.IndexOf(DailyDarkEnd, darkBody, StringComparison.Ordinal);
            if (darkEnd < 0) return null;

            Theme t = GetTheme(name);
            string css = BuildDailyCss(t);
            string svg = BuildDailySvgBase64(t);
            string darkVal = t.Dark ? "!0" : "!1";

            return existing.Substring(0, cssBody)
                + css
                + DailyCssEnd
                + svg
                + existing.Substring(svgEnd, darkBody - svgEnd)
                + darkVal
                + existing.Substring(darkEnd);
        }

        internal static bool MatchesStrings(RegistryKey settings, Dictionary<string, string> values)
        {
            if (settings == null) return false;
            foreach (KeyValuePair<string, string> item in values)
                if ((settings.GetValue(item.Key) as string) != item.Value) return false;
            return true;
        }

        internal static bool MatchesInts(RegistryKey storage, Dictionary<string, int> values)
        {
            if (storage == null) return false;
            foreach (KeyValuePair<string, int> item in values)
            {
                object cur = storage.GetValue(item.Key);
                if (!(cur is int) || (int)cur != item.Value) return false;
            }
            return true;
        }

        internal static bool AllMatches(string name)
        {
            return AllMatches(Registry.LocalMachine, name);
        }

        internal static bool AllMatches(RegistryKey hive, string name)
        {
            return hive != null && FirstMismatch(hive, name) == null;
        }

        internal static string FirstMismatch(RegistryKey hive, string name)
        {
            if (!CheckStyler(hive, TaskbarMod, TaskbarValues(name), null, null)) return TaskbarMod;
            if (!CheckStyler(hive, ExplorerMod, ExplorerValues(name), null, null)) return ExplorerMod;
            if (!CheckStyler(hive, NotificationMod, NotificationValues(name), null, null)) return NotificationMod;
            if (!CheckStyler(hive, StartMenuMod, StartMenuValues(name), name, null)) return StartMenuMod;
            if (!CheckStyler(hive, DynamicIslandMod, DynamicIslandSettings(name), null, DynamicIslandWritable())) return DynamicIslandMod;
            if (!CheckMacIsland(hive, MacIslandWritable(name))) return MacIslandMod;
            return null;
        }

        static bool CheckStyler(RegistryKey hive, string modName, Dictionary<string, string> values, string dailyThemeName, Dictionary<string, int> writable)
        {
            using (RegistryKey mod = hive.OpenSubKey(ModsRoot + "\\" + modName))
            {
                if (mod == null || !object.Equals(mod.GetValue("Disabled"), 0)) return true; // skip disabled/missing mods
                using (RegistryKey settings = mod.OpenSubKey("Settings"))
                {
                    if (!MatchesStrings(settings, values)) return false;
                    if (dailyThemeName != null)
                    {
                        string curJs = settings.GetValue("webContentCustomJs") as string;
                        string nextJs = TryPatchDailyJs(curJs, dailyThemeName);
                        if (nextJs != null && nextJs != curJs) return false;
                    }
                }
            }
            if (writable != null)
            {
                using (RegistryKey storage = hive.OpenSubKey(WritableRoot + "\\" + modName + "\\LocalStorage"))
                {
                    if (!MatchesInts(storage, writable)) return false;
                }
            }
            return true;
        }

        static bool CheckMacIsland(RegistryKey hive, Dictionary<string, int> writable)
        {
            using (RegistryKey mod = hive.OpenSubKey(ModsRoot + "\\" + MacIslandMod))
            {
                if (mod == null || !object.Equals(mod.GetValue("Disabled"), 0)) return true;
            }
            using (RegistryKey storage = hive.OpenSubKey(WritableRoot + "\\" + MacIslandMod + "\\LocalStorage"))
            {
                return MatchesInts(storage, writable);
            }
        }

#if TASKBAR_HELPER
        static bool RequirePrefix(RegistryKey settings, string key, string prefix)
        {
            string old = settings.GetValue(key) as string;
            return old != null && settings.GetValueKind(key) == RegistryValueKind.String &&
                old.StartsWith(prefix, StringComparison.Ordinal);
        }

        static bool AllowMissingOrMatch(RegistryKey settings, string key, string expectedOrPrefix, bool prefix)
        {
            object cur = settings.GetValue(key);
            if (cur == null) return true;
            string s = cur as string;
            if (s == null || settings.GetValueKind(key) != RegistryValueKind.String) return false;
            return prefix ? s.StartsWith(expectedOrPrefix, StringComparison.Ordinal) : s == expectedOrPrefix;
        }

        static bool AllowMissingOrReqTheme(RegistryKey settings, string key)
        {
            object cur = settings.GetValue(key);
            if (cur == null) return true;
            string s = cur as string;
            return s == "RequestedTheme=1" || s == "RequestedTheme=2";
        }

        static bool AllowMissingOrRule(RegistryKey settings, string targetKey, string targetVal, string styleKey)
        {
            object t = settings.GetValue(targetKey);
            object s = settings.GetValue(styleKey);
            if (t == null && s == null) return true;
            if ((t as string) != targetVal) return false;
            string sv = s as string;
            return sv == null || sv == "RequestedTheme=1" || sv == "RequestedTheme=2";
        }

        static bool IsTaskbarCompatible(RegistryKey settings, Dictionary<string, string> baseValues)
        {
            if ((settings.GetValue("theme") as string) != "Blob") return false;
            if (!AllowMissingOrRule(settings, "controlStyles[14].target", "Taskbar.TaskbarFrame, SystemTray.SystemTrayFrame", "controlStyles[14].styles[0]")) return false;
            if (settings.GetValue("controlStyles[14].styles[1]") != null) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[15].target", TrayGlyphTarget, false)) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[15].styles[0]", TrayGlyphInk, false)) return false;
            if (settings.GetValue("controlStyles[15].styles[1]") != null) return false;
            for (int i = 0; i < 16; i++)
            {
                string key = "themeResourceVariables[" + i + "]";
                string val = baseValues[key];
                string prefix = val.Substring(0, val.IndexOf('#') + 1);
                if (!RequirePrefix(settings, key, prefix)) return false;
            }
            return true;
        }

        static bool CanExtendTaskbarAltTab(RegistryKey settings)
        {
            if ((settings.GetValue("controlStyles[11].target") as string) != AltTabListTarget) return false;
            if ((settings.GetValue("controlStyles[12].target") as string) != AltTabItemBorderTarget) return false;
            if ((settings.GetValue("controlStyles[13].target") as string) != AltTabItemTarget) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[11].styles[2]")) return false;
            if (!RequirePrefix(settings, "themeResourceVariables[16]", "MapleShellSurface@Light=#")) return false;
            if (!RequirePrefix(settings, "themeResourceVariables[17]", "MapleShellSurface@Dark=#")) return false;
            if (!RequirePrefix(settings, "themeResourceVariables[18]", "MapleShellHover@Light=#")) return false;
            if (!RequirePrefix(settings, "themeResourceVariables[19]", "MapleShellHover@Dark=#")) return false;
            if (!RequirePrefix(settings, "themeResourceVariables[20]", "MapleShellSelected@Light=#")) return false;
            if (!RequirePrefix(settings, "themeResourceVariables[21]", "MapleShellSelected@Dark=#")) return false;
            if (!RequirePrefix(settings, "controlStyles[12].styles[2]", "BorderBrush@PointerOver=#")) return false;
            if (!RequirePrefix(settings, "controlStyles[12].styles[3]", "BorderBrush@Selected=#")) return false;
            if (!RequirePrefix(settings, "controlStyles[12].styles[4]", "BorderBrush@PointerOverSelected=#")) return false;
            if (!RequirePrefix(settings, "controlStyles[13].styles[0]", "FocusVisualPrimaryBrush=#")) return false;
            if (!RequirePrefix(settings, "controlStyles[13].styles[1]", "FocusVisualSecondaryBrush=#")) return false;
            return true;
        }

        static bool IsExplorerCompatible(RegistryKey settings)
        {
            string theme = settings.GetValue("theme") as string;
            if (!string.IsNullOrEmpty(theme)) return false;
            string[] roles = { "MapleShellSurface", "MapleShellRaised", "MapleShellStroke", "MapleShellHover", "MapleShellSelected" };
            for (int i = 0; i < roles.Length; i++)
            {
                if (!RequirePrefix(settings, "themeResourceVariables[" + (2 * i) + "]", roles[i] + "@Light=#")) return false;
                if (!RequirePrefix(settings, "themeResourceVariables[" + (2 * i + 1) + "]", roles[i] + "@Dark=#")) return false;
            }
            if ((settings.GetValue("controlStyles[5].target") as string) != ExplorerNavTarget) return false;
            if ((settings.GetValue("controlStyles[6].target") as string) != ExplorerAddressTarget) return false;
            if ((settings.GetValue("controlStyles[9].target") as string) != ExplorerCmdBarTarget) return false;
            if ((settings.GetValue("controlStyles[12].target") as string) != ExplorerOverflowTarget) return false;
            if ((settings.GetValue("controlStyles[14].target") as string) != ExplorerFlyoutTarget) return false;
            if ((settings.GetValue("controlStyles[17].target") as string) != MenuFlyoutTarget) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[5].styles[1]")) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[6].styles[4]")) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[9].styles[1]")) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[12].styles[4]")) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[14].styles[4]")) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[17].styles[1]")) return false;
            if (!AllowMissingOrRule(settings, "controlStyles[20].target", ExplorerTabTarget, "controlStyles[20].styles[0]")) return false;
            return true;
        }

        static bool IsNotificationCompatible(RegistryKey settings)
        {
            string theme = settings.GetValue("theme") as string;
            if (!string.IsNullOrEmpty(theme)) return false;
            string[] roles =
            {
                "MapleShellSurface", "MapleShellRaised", "MapleShellStroke", "MapleShellHover",
                "MapleShellSelected", "MapleShellInk", "MapleShellStrong", "MapleShellInverse", "MapleShellTrack"
            };
            for (int i = 0; i < roles.Length; i++)
            {
                if (!RequirePrefix(settings, "themeResourceVariables[" + (2 * i) + "]", roles[i] + "@Light=#")) return false;
                if (!RequirePrefix(settings, "themeResourceVariables[" + (2 * i + 1) + "]", roles[i] + "@Dark=#")) return false;
            }
            if ((settings.GetValue("controlStyles[3].target") as string) != NotifMainTarget) return false;
            if ((settings.GetValue("controlStyles[5].target") as string) != NotifToastTarget) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[3].styles[4]")) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[5].styles[4]")) return false;
            if (!AllowMissingOrRule(settings, "controlStyles[10].target", NotifContentTarget, "controlStyles[10].styles[0]")) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[11].target", NotifTextTarget, false)) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[11].styles[0]", ShellInk, false)) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[12].target", NotifGlyphTarget, false)) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[12].styles[0]", ShellInk, false)) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[12].styles[1]", NotifIconFont, false)) return false;
            if (settings.GetValue("controlStyles[10].styles[1]") != null ||
                settings.GetValue("controlStyles[11].styles[1]") != null ||
                settings.GetValue("controlStyles[12].styles[2]") != null) return false;
            return true;
        }

        static bool SearchStyleCompatible(RegistryKey settings, int index, string target, string property)
        {
            string key = "webContentStyles[" + index + "]";
            string selector = settings.GetValue(key + ".target", "") as string;
            string style = settings.GetValue(key + ".styles[0]", "") as string;
            if (selector == "" && style == "") return true;
            if (selector != target || style == null) return false;
            return System.Text.RegularExpressions.Regex.IsMatch(style, "^" + property + ": #[0-9A-F]{6} !important$");
        }

        static bool IsStartMenuCompatible(RegistryKey settings)
        {
            string theme = settings.GetValue("theme") as string;
            if (!string.IsNullOrEmpty(theme)) return false;
            string[] roles =
            {
                "MapleShellSurface", "MapleShellRaised", "MapleShellStroke",
                "MapleShellHover", "MapleShellSelected", "MapleShellInk"
            };
            for (int i = 0; i < roles.Length; i++)
            {
                if (!RequirePrefix(settings, "themeResourceVariables[" + (2 * i) + "]", roles[i] + "@Light=#")) return false;
                if (!RequirePrefix(settings, "themeResourceVariables[" + (2 * i + 1) + "]", roles[i] + "@Dark=#")) return false;
            }
            if ((settings.GetValue("controlStyles[0].target") as string) != "TextBlock") return false;
            if (!RequirePrefix(settings, "controlStyles[0].styles[0]", "FontFamily=")) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[0].styles[1]", ShellInk, false)) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[17].target", "FontIcon, SymbolIcon", false)) return false;
            if (!AllowMissingOrMatch(settings, "controlStyles[17].styles[0]", ShellInk, false)) return false;
            if (!SearchStyleCompatible(settings, 0, SearchText, "color") ||
                !SearchStyleCompatible(settings, 1, SearchGlyph, "fill") ||
                !SearchStyleCompatible(settings, 2, SearchHover, "background-color")) return false;
            if ((settings.GetValue("controlStyles[4].target") as string) != StartBorderTarget) return false;
            if ((settings.GetValue("controlStyles[13].target") as string) != MenuFlyoutTarget) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[4].styles[4]")) return false;
            if (!AllowMissingOrReqTheme(settings, "controlStyles[13].styles[1]")) return false;
            if (!AllowMissingOrRule(settings, "controlStyles[16].target", StartRootTarget, "controlStyles[16].styles[0]")) return false;
            return true;
        }

        static bool IsDynamicIslandCompatible(RegistryKey settings)
        {
            string preset = settings.GetValue("Themes.ThemePreset") as string;
            if (preset == null || preset != "custom") return false;
            if (!AllowMissingOrMatch(settings, "Themes.AccentColorMode", "custom", false)) return false;
            if (!AllowMissingOrMatch(settings, "Themes.CustomAccentHex", "#", true)) return false;
            if (!AllowMissingOrMatch(settings, "Themes.ContourBorderHex", "#", true)) return false;
            if (!AllowMissingOrMatch(settings, "Themes.PillBgColor", "#", true)) return false;
            if (!AllowMissingOrMatch(settings, "Themes.TextPrimaryColor", "#", true)) return false;
            if (!AllowMissingOrMatch(settings, "Themes.TextSecondaryColor", "#", true)) return false;
            return true;
        }

        static void BumpSettingsChangeTime(RegistryKey mod)
        {
            object cur = mod.GetValue("SettingsChangeTime");
            int oldStamp = (cur is int) ? (int)cur : 0;
            int stamp = (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() & 0x7fffffff);
            if (stamp == oldStamp) stamp ^= 1;
            mod.SetValue("SettingsChangeTime", stamp, RegistryValueKind.DWord);
        }

        static bool ApplyStringDictWithRollback(RegistryKey mod, RegistryKey settings, Dictionary<string, string> values, bool bumpWhenChanged)
        {
            if (MatchesStrings(settings, values)) return false;
            Dictionary<string, string> previous = new Dictionary<string, string>();
            try
            {
                foreach (KeyValuePair<string, string> item in values)
                {
                    string old = settings.GetValue(item.Key) as string;
                    if (old == item.Value) continue;
                    previous[item.Key] = old;
                    settings.SetValue(item.Key, item.Value, RegistryValueKind.String);
                }
                if (!MatchesStrings(settings, values)) throw new InvalidOperationException();
                if (bumpWhenChanged) BumpSettingsChangeTime(mod);
                return true;
            }
            catch
            {
                foreach (KeyValuePair<string, string> item in previous)
                    if (item.Value == null) settings.DeleteValue(item.Key, false);
                    else settings.SetValue(item.Key, item.Value, RegistryValueKind.String);
                throw;
            }
        }

        static bool ApplyIntDictWithRollback(RegistryKey storage, Dictionary<string, int> values)
        {
            if (MatchesInts(storage, values)) return false;
            Dictionary<string, object> previous = new Dictionary<string, object>();
            Dictionary<string, RegistryValueKind> kinds = new Dictionary<string, RegistryValueKind>();
            try
            {
                foreach (KeyValuePair<string, int> item in values)
                {
                    object old = storage.GetValue(item.Key);
                    if (old is int && (int)old == item.Value) continue;
                    previous[item.Key] = old;
                    if (old != null) kinds[item.Key] = storage.GetValueKind(item.Key);
                    storage.SetValue(item.Key, item.Value, RegistryValueKind.DWord);
                }
                if (!MatchesInts(storage, values)) throw new InvalidOperationException();
                return true;
            }
            catch
            {
                foreach (KeyValuePair<string, object> item in previous)
                    if (item.Value == null) storage.DeleteValue(item.Key, false);
                    else storage.SetValue(item.Key, item.Value, kinds[item.Key]);
                throw;
            }
        }

        static int ApplyTaskbarMod(RegistryKey hive, string choice)
        {
            using (RegistryKey mod = hive.OpenSubKey(ModsRoot + "\\" + TaskbarMod, true))
            {
                if (mod == null || !object.Equals(mod.GetValue("Disabled"), 0) || !(mod.GetValue("SettingsChangeTime") is int)) return 2;
                using (RegistryKey settings = mod.OpenSubKey("Settings", true))
                {
                    Dictionary<string, string> baseValues = TaskbarPalette.Values(choice);
                    if (settings == null || !IsTaskbarCompatible(settings, baseValues)) return 3;
                    Dictionary<string, string> values = CanExtendTaskbarAltTab(settings) ? TaskbarValues(choice) : baseValues;
                    ApplyStringDictWithRollback(mod, settings, values, true);
                    return 0;
                }
            }
        }

        static int ApplyExplorerMod(RegistryKey hive, string choice)
        {
            using (RegistryKey mod = hive.OpenSubKey(ModsRoot + "\\" + ExplorerMod, true))
            {
                if (mod == null || !object.Equals(mod.GetValue("Disabled"), 0) || !(mod.GetValue("SettingsChangeTime") is int)) return 2;
                using (RegistryKey settings = mod.OpenSubKey("Settings", true))
                {
                    if (settings == null || !IsExplorerCompatible(settings)) return 3;
                    ApplyStringDictWithRollback(mod, settings, ExplorerValues(choice), true);
                    return 0;
                }
            }
        }

        static int ApplyNotificationMod(RegistryKey hive, string choice)
        {
            using (RegistryKey mod = hive.OpenSubKey(ModsRoot + "\\" + NotificationMod, true))
            {
                if (mod == null || !object.Equals(mod.GetValue("Disabled"), 0) || !(mod.GetValue("SettingsChangeTime") is int)) return 2;
                using (RegistryKey settings = mod.OpenSubKey("Settings", true))
                {
                    if (settings == null || !IsNotificationCompatible(settings)) return 3;
                    ApplyStringDictWithRollback(mod, settings, NotificationValues(choice), true);
                    return 0;
                }
            }
        }

        static int ApplyStartMenuMod(RegistryKey hive, string choice)
        {
            using (RegistryKey mod = hive.OpenSubKey(ModsRoot + "\\" + StartMenuMod, true))
            {
                if (mod == null || !object.Equals(mod.GetValue("Disabled"), 0) || !(mod.GetValue("SettingsChangeTime") is int)) return 2;
                using (RegistryKey settings = mod.OpenSubKey("Settings", true))
                {
                    if (settings == null || !IsStartMenuCompatible(settings)) return 3;
                    Dictionary<string, string> values = StartMenuValues(choice);
                    string curJs = settings.GetValue("webContentCustomJs") as string;
                    string nextJs = TryPatchDailyJs(curJs, choice);
                    if (nextJs != null && nextJs != curJs)
                    {
                        values["webContentCustomJs"] = nextJs;
                    }
                    ApplyStringDictWithRollback(mod, settings, values, true);
                    return 0;
                }
            }
        }

        static int ApplyDynamicIslandMod(RegistryKey hive, string choice)
        {
            using (RegistryKey mod = hive.OpenSubKey(ModsRoot + "\\" + DynamicIslandMod, true))
            {
                if (mod == null || !object.Equals(mod.GetValue("Disabled"), 0) || !(mod.GetValue("SettingsChangeTime") is int)) return 2;
                bool changed = false;
                using (RegistryKey settings = mod.OpenSubKey("Settings", true))
                {
                    if (settings == null || !IsDynamicIslandCompatible(settings)) return 3;
                    changed |= ApplyStringDictWithRollback(mod, settings, DynamicIslandSettings(choice), false);
                }
                using (RegistryKey storage = hive.OpenSubKey(WritableRoot + "\\" + DynamicIslandMod + "\\LocalStorage", true))
                {
                    if (storage != null)
                        changed |= ApplyIntDictWithRollback(storage, DynamicIslandWritable());
                }
                if (changed) BumpSettingsChangeTime(mod);
                return 0;
            }
        }

        static int ApplyMacIslandMod(RegistryKey hive, string choice)
        {
            using (RegistryKey mod = hive.OpenSubKey(ModsRoot + "\\" + MacIslandMod, true))
            {
                if (mod == null || !object.Equals(mod.GetValue("Disabled"), 0) || !(mod.GetValue("SettingsChangeTime") is int)) return 2;
                using (RegistryKey storage = hive.OpenSubKey(WritableRoot + "\\" + MacIslandMod + "\\LocalStorage", true))
                {
                    if (storage == null) return 2;
                    bool changed = ApplyIntDictWithRollback(storage, MacIslandWritable(choice));
                    if (changed) BumpSettingsChangeTime(mod);
                    return 0;
                }
            }
        }

        // Returns 0 when every enabled compatible mod synced cleanly.
        // Exit code 2 = at least one mod unavailable/disabled; 3 = incompatible profile;
        // missing/disabled optional mods do not block the remaining healthy mods.
        internal static int ApplyAll(RegistryKey hive, string choice)
        {
            GetTheme(choice); // validate choice against allowlist before touching anything
            int[] results = new int[6];
            results[0] = ApplyTaskbarMod(hive, choice);
            results[1] = ApplyExplorerMod(hive, choice);
            results[2] = ApplyNotificationMod(hive, choice);
            results[3] = ApplyStartMenuMod(hive, choice);
            results[4] = ApplyDynamicIslandMod(hive, choice);
            results[5] = ApplyMacIslandMod(hive, choice);
            // Taskbar is required to keep backward compatibility with exit code contract;
            // report worst non-disabled conflict across the other mods.
            if (results[0] != 0) return results[0];
            for (int i = 1; i < results.Length; i++)
                if (results[i] == 3) return 3;
            return 0;
        }
#endif
    }
}
