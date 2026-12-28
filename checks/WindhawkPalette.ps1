# Exercise the compiled helper on a throwaway, non-admin HKCU clone of all six
# live Windhawk mods (never touches HKLM). Run in 64-bit PowerShell.
param([Parameter(Mandatory)][string]$Helper, [switch]$StartOnly, [string]$Art)
$ErrorActionPreference='Stop'
if (![Environment]::Is64BitProcess) { throw 'Run in 64-bit PowerShell.' }

$mods = @(
    'windows-11-taskbar-styler',
    'windows-11-file-explorer-styler',
    'windows-11-notification-center-styler',
    'windows-11-start-menu-styler',
    'dynamic-island-for-windows',
    'mac-island-dock'
)
$writableMods = @('dynamic-island-for-windows', 'mac-island-dock')
$themes = @('MapleSunset','MapleDusk','SakuraLight','SakuraDark','TokyoNight','PepsiLight','CocaColaDark','IcedCappLight','EspressoDark','LemonadeLight','PoisonDartFrog')

$helperPath = (Resolve-Path -LiteralPath $Helper).Path
$asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($helperPath))
$wp = $asm.GetType('MapleBar.WindhawkPalette')
$applyAll = $wp.GetMethod('ApplyAll', [Reflection.BindingFlags]'NonPublic,Static')
$allMatches = $wp.GetMethod('AllMatches', [Reflection.BindingFlags]'NonPublic,Static', $null, @([Microsoft.Win32.RegistryKey], [string]), $null)
$getTheme = $wp.GetMethod('GetTheme', [Reflection.BindingFlags]'NonPublic,Static')
$buildSvg = $wp.GetMethod('BuildDailySvgBase64', [Reflection.BindingFlags]'NonPublic,Static')

$testRootPath = 'Software\MapleBarWindhawkTest-' + [guid]::NewGuid().ToString('N')
$testHive = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($testRootPath)

function Copy-Key([Microsoft.Win32.RegistryKey]$src, [Microsoft.Win32.RegistryKey]$dst) {
    foreach ($n in $src.GetValueNames()) {
        $dst.SetValue($n, $src.GetValue($n), $src.GetValueKind($n))
    }
    foreach ($sub in $src.GetSubKeyNames()) {
        $s2 = $src.OpenSubKey($sub)
        $d2 = $dst.CreateSubKey($sub)
        try { Copy-Key $s2 $d2 } finally { $d2.Dispose(); $s2.Dispose() }
    }
}

function Measure-Luminance([string]$hex) {
    $rgb = $hex.Substring($hex.Length - 6)
    $lin = @()
    foreach ($i in 0,2,4) {
        $c = [Convert]::ToInt32($rgb.Substring($i, 2), 16) / 255.0
        if ($c -le 0.04045) { $lin += $c / 12.92 } else { $lin += [Math]::Pow((($c + 0.055) / 1.055), 2.4) }
    }
    return $lin[0]*0.2126 + $lin[1]*0.7152 + $lin[2]*0.0722
}

function Measure-Contrast([string]$a, [string]$b) {
    $la = Measure-Luminance $a
    $lb = Measure-Luminance $b
    return ([Math]::Max($la,$lb) + 0.05) / ([Math]::Min($la,$lb) + 0.05)
}

function Assert-StartColors($skStart, $tObj, $name) {
    if ($skStart.GetValue('controlStyles[17].target') -cne 'FontIcon, SymbolIcon' -or
        $skStart.GetValue('controlStyles[17].styles[0]') -cne $skStart.GetValue('controlStyles[0].styles[1]') -or
        $skStart.GetValue('controlStyles[0].target') -cne 'TextBlock' -or
        $skStart.GetValue('controlStyles[0].styles[1]') -cne 'Foreground:=<SolidColorBrush Color="{ThemeResource MapleShellInk}"/>') {
        throw "Start labels still inherit the system foreground on $name"
    }
    if ($skStart.GetValue('webContentStyles[0].target') -notlike '*#qfContainer*' -or
        $skStart.GetValue('webContentStyles[0].styles[0]') -cne "color: #$($tObj.Ink) !important" -or
        $skStart.GetValue('webContentStyles[1].styles[0]') -cne "fill: #$($tObj.Ink) !important" -or
        $skStart.GetValue('webContentStyles[2].styles[0]') -cne "background-color: #$($tObj.Hover) !important") {
        throw "Search colors do not match Start on $name"
    }
    foreach ($surface in 'Surface','Raised','Hover','Selected') {
        if ((Measure-Contrast $tObj.Ink $tObj.$surface) -lt 4.5) { throw "Low Start/Search contrast on $name $surface" }
    }
}

try {
    if ($StartOnly) {
        # CI has no Windhawk installation. Exercise the release helper on a
        # disposable copy of the pre-upgrade Start profile and compare app art.
        $path = 'SOFTWARE\Windhawk\Engine\Mods\windows-11-start-menu-styler'
        $start = $testHive.CreateSubKey($path)
        $settings = $start.CreateSubKey('Settings')
        try {
            $start.SetValue('Disabled',0)
            $start.SetValue('SettingsChangeTime',1)
            $profile = Get-Content -Raw -LiteralPath "$PSScriptRoot\..\themes\Windhawk\windows-11-start-menu-styler.json" | ConvertFrom-Json -AsHashtable
            foreach ($item in $profile.GetEnumerator()) {
                if ($item.Key -notmatch '^webContentStyles|^controlStyles\[17\]|^controlStyles\[0\]\.styles\[1\]') {
                    $settings.SetValue($item.Key, $item.Value)
                }
            }
            $apply = $wp.GetMethod('ApplyStartMenuMod', [Reflection.BindingFlags]'NonPublic,Static')
            foreach ($i in 0..10 + 5,4,5) {
                $name = $themes[$i]
                if ($apply.Invoke($null,@($testHive,$name)) -ne 0) { throw "Start upgrade failed on $name" }
                Assert-StartColors $settings ($getTheme.Invoke($null,@($name))) $name
                $palette = Get-Content -Raw -LiteralPath "$Art\$i.json" | ConvertFrom-Json -AsHashtable
                $taskbar = $wp.GetMethod('TaskbarValues',[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,@($name))
                $tray = $palette['windows-11-taskbar-styler']
                foreach ($key in 'controlStyles[15].target','controlStyles[15].styles[0]') {
                    if ($tray[$key] -cne $taskbar[$key]) { throw "Packaged taskbar icon rule differs at $key" }
                }
                $expected = $palette['windows-11-start-menu-styler']
                if ($palette.key -cne $name -or !$expected.Contains('webContentStyles[0].styles[0]')) { throw "Incomplete Start art for $name" }
                foreach ($item in $expected.GetEnumerator()) {
                    if ($settings.GetValue($item.Key) -cne $item.Value) { throw "Desktop and helper differ on $name $($item.Key)" }
                    if ($i -eq 0 -and $profile[$item.Key] -cne $item.Value) { throw "Start profile mismatch at $($item.Key)" }
                }
            }
        } finally { $settings.Dispose(); $start.Dispose() }
        'PASS packaged Start and Search colors, 11 palettes and light-dark-light return'
        return
    }
    # Snapshot live HKLM keys into throwaway HKCU root.
    $srcMods = [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods')
    $srcWritable = [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey('SOFTWARE\Windhawk\Engine\ModsWritable')
    try {
        foreach ($m in $mods) {
            $sm = $srcMods.OpenSubKey($m)
            if (!$sm) { throw "Missing live mod $m" }
            $dm = $testHive.CreateSubKey("SOFTWARE\Windhawk\Engine\Mods\$m")
            try { Copy-Key $sm $dm } finally { $dm.Dispose(); $sm.Dispose() }
        }
        foreach ($m in $writableMods) {
            $sw = $srcWritable.OpenSubKey("$m\LocalStorage")
            if ($sw) {
                $dw = $testHive.CreateSubKey("SOFTWARE\Windhawk\Engine\ModsWritable\$m\LocalStorage")
                try { Copy-Key $sw $dw } finally { $dw.Dispose(); $sw.Dispose() }
            }
        }
    } finally {
        if ($srcWritable) { $srcWritable.Dispose() }
        if ($srcMods) { $srcMods.Dispose() }
    }

    # Record untouched non-theme values for Windows mods to guarantee zero collateral edits.
    $origSnapshot = @{}
    foreach ($m in $mods) {
        $s = $testHive.OpenSubKey("SOFTWARE\Windhawk\Engine\Mods\$m\Settings")
        if ($s) {
            $ht = @{}
            foreach ($n in $s.GetValueNames()) { $ht[$n] = $s.GetValue($n) }
            $origSnapshot[$m] = $ht
            $s.Dispose()
        }
    }

    $allowedPatterns = @{
        'windows-11-taskbar-styler' = '^themeResourceVariables\[(\d|1\d|2[01])\]$|^controlStyles\[(11\]\.styles\[2\]|12\]\.styles\[[234]\]|13\]\.styles\[[01]\]|14\]\.(target|styles\[0\]))$'
        'windows-11-file-explorer-styler' = '^themeResourceVariables\[[0-9]\]$|^controlStyles\[(5\]\.styles\[1\]|6\]\.styles\[4\]|9\]\.styles\[1\]|12\]\.styles\[4\]|14\]\.styles\[4\]|17\]\.styles\[1\]|20\]\.(target|styles\[0\]))$'
        'windows-11-notification-center-styler' = '^themeResourceVariables\[(\d|1[0-7])\]$|^controlStyles\[([35]\]\.styles\[4\]|10\]\.styles\[0\])$'
        'windows-11-start-menu-styler' = '^themeResourceVariables\[(\d|1[01])\]$|^controlStyles\[(0\]\.styles\[1\]|4\]\.styles\[4\]|13\]\.styles\[1\]|1[67]\]\.(target|styles\[0\]))$|^webContent(CustomJs|Styles\[[012]\]\.(target|styles\[0\]))$'
        'dynamic-island-for-windows' = '^Themes\.(ThemePreset|AccentColorMode|CustomAccentHex|CalendarAccent|ContourBorderMode|ContourBorderHex|PillBgColor|TextPrimaryColor|TextSecondaryColor|FontFamily)$'
        'mac-island-dock' = '^$'
    }

    $jsCheckDir = Join-Path $env:TEMP ('maple-wh-js-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path $jsCheckDir | Out-Null
    try {
        # Start the clone on a different palette even if the live theme is Maple Sunset.
        if ($applyAll.Invoke($null,@($testHive,$themes[-1])) -ne 0) { throw 'Could not seed Windhawk test profiles' }
        foreach ($name in $themes) {
            $stampsBefore = @{}
            foreach ($m in $mods) {
                $mk = $testHive.OpenSubKey("SOFTWARE\Windhawk\Engine\Mods\$m")
                $stampsBefore[$m] = $mk.GetValue('SettingsChangeTime')
                $mk.Dispose()
            }

            $rc = $applyAll.Invoke($null, @($testHive, $name))
            if ($rc -ne 0) { throw "ApplyAll failed on $name with exit code $rc" }
            if (-not $allMatches.Invoke($null, @($testHive, $name))) { throw "AllMatches returned false after ApplyAll on $name" }

            # Confirm every mod bumped SettingsChangeTime once on change.
            $stampsAfter = @{}
            foreach ($m in $mods) {
                $mk = $testHive.OpenSubKey("SOFTWARE\Windhawk\Engine\Mods\$m")
                $stampsAfter[$m] = $mk.GetValue('SettingsChangeTime')
                $mk.Dispose()
                if ($stampsAfter[$m] -eq $stampsBefore[$m]) { throw "SettingsChangeTime did not bump for $m on $name" }
            }

            # Re-applying the exact same theme must be a no-op with zero reloads.
            $rc2 = $applyAll.Invoke($null, @($testHive, $name))
            if ($rc2 -ne 0) { throw "Re-apply failed on $name with $rc2" }
            foreach ($m in $mods) {
                $mk = $testHive.OpenSubKey("SOFTWARE\Windhawk\Engine\Mods\$m")
                $s2 = $mk.GetValue('SettingsChangeTime')
                $mk.Dispose()
                if ($s2 -ne $stampsAfter[$m]) { throw "Repeated $name triggered reload on $m" }
            }

            # Confirm zero collateral edits to unrelated settings.
            foreach ($m in $mods) {
                if (!$origSnapshot.ContainsKey($m)) { continue }
                $sk = $testHive.OpenSubKey("SOFTWARE\Windhawk\Engine\Mods\$m\Settings")
                try {
                    $pat = $allowedPatterns[$m]
                    foreach ($n in $origSnapshot[$m].Keys) {
                        if ($n -match $pat) { continue }
                        if ($sk.GetValue($n) -cne $origSnapshot[$m][$n]) { throw "Unrelated edit to $m\$n on $name" }
                    }
                } finally { $sk.Dispose() }
            }

            # Check Maple Daily JS syntax (node) and SVG XML validity.
            $skStart = $testHive.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods\windows-11-start-menu-styler\Settings')
            $tObj = $getTheme.Invoke($null, @($name))
            try {
                $dailyJs = $skStart.GetValue('webContentCustomJs')
                Assert-StartColors $skStart $tObj $name
            } finally { $skStart.Dispose() }
            if ($dailyJs) {
                $jsFile = Join-Path $jsCheckDir "$name.js"
                [IO.File]::WriteAllText($jsFile, $dailyJs, [Text.UTF8Encoding]::new($false))
                node --check $jsFile
                if ($LASTEXITCODE -ne 0) { throw "Invalid Maple Daily JS syntax for $name" }
            }
            $tray = $testHive.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods\windows-11-taskbar-styler\Settings')
            try {
                $targets = $tray.GetValue('controlStyles[15].target')
                if ($targets -notlike '*SystemTray.TextIconContent*' -or $targets -notlike '*SystemTray.BatteryIconContent*' -or
                    $targets -match 'Image|NotifyIconView' -or
                    $tray.GetValue('controlStyles[15].styles[0]') -cne 'Foreground:=<SolidColorBrush Color="{ThemeResource MapleClock}"/>') {
                    throw "Missing or overbroad system icon rule on $name"
                }
                $ink = $tray.GetValue('themeResourceVariables[8]').Split('#')[-1]
                if ($tray.GetValue('themeResourceVariables[9]') -cne "MapleClock@Dark=#$ink") {
                    throw "Inconsistent icon foreground on $name"
                }
                foreach ($stop in 0,2,4) {
                    $bg = $tray.GetValue("themeResourceVariables[$stop]").Split('#')[-1]
                    if ((Measure-Contrast $ink $bg) -lt 4.5 -or ((Measure-Luminance $ink) -gt (Measure-Luminance $bg)) -ne $tObj.Dark) {
                        throw "Incorrect system icon contrast on $name"
                    }
                }
            } finally { $tray.Dispose() }
            $ns = $testHive.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods\windows-11-notification-center-styler\Settings')
            try {
                $mode = if ($tObj.Dark) { 'RequestedTheme=2' } else { 'RequestedTheme=1' }
                $ink = 'Foreground:=<SolidColorBrush Color="{ThemeResource MapleShellInk}"/>'
                if ($ns.GetValue('controlStyles[10].styles[0]') -cne $mode -or
                    $ns.GetValue('controlStyles[10].target') -notlike '*ActionCenter.ToastContentView*' -or
                    $ns.GetValue('controlStyles[10].target') -notlike '*ActionCenter.NotificationContentView*') {
                    throw "Notification content still inherits the Windows theme on $name"
                }
                foreach ($id in 'SenderName','MessageText','Attribution','TextContentPanel') {
                    if ($ns.GetValue('controlStyles[11].target') -notlike "*#$id*") { throw "Missing notification $id" }
                }
                if ($ns.GetValue('controlStyles[11].styles[0]') -cne $ink -or
                    $ns.GetValue('controlStyles[12].styles[0]') -cne $ink -or
                    $ns.GetValue('controlStyles[12].styles[1]') -cne 'FontFamily=Segoe Fluent Icons' -or
                    $ns.GetValue('themeResourceVariables[10]') -cne "MapleShellInk@Light=#$($tObj.Ink)" -or
                    $ns.GetValue('themeResourceVariables[11]') -cne "MapleShellInk@Dark=#$($tObj.Ink)") {
                    throw "Incorrect notification ink or action glyphs on $name"
                }
            } finally { $ns.Dispose() }
            $svgText = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($buildSvg.Invoke($null, @($tObj))))
            [xml]$null = $svgText

            # Check contrast across all key foreground/background pairs.
            $cTextSurf = Measure-Contrast $tObj.Text $tObj.Surface
            $cTextRaised = Measure-Contrast $tObj.Text $tObj.Raised
            $cSoftSurf = Measure-Contrast $tObj.Soft $tObj.Surface
            $cInkSurf = Measure-Contrast $tObj.Ink $tObj.Surface
            $cAccentSurf = Measure-Contrast $tObj.Accent $tObj.Surface
            $cInvStrong = Measure-Contrast $tObj.Inverse $tObj.Accent
            $cBanner = Measure-Contrast $tObj.BannerInk $tObj.Sky1
            $cIslandIcon = Measure-Contrast $tObj.IslandIcon $tObj.IslandBg
            $cGold = Measure-Contrast $tObj.Gold $tObj.Surface
            $minText = ($cTextSurf,$cTextRaised,$cSoftSurf,$cInkSurf,$cInvStrong,$cBanner,$cGold | Measure-Object -Minimum).Minimum
            $minIcon = ($cAccentSurf,$cIslandIcon | Measure-Object -Minimum).Minimum
            if ($minText -lt 4.5) { throw "Low text contrast ($minText) on $name" }
            if ($minIcon -lt 4.5) { throw "Low accent/icon contrast ($minIcon) on $name" }
            "PASS $name | minText=$([Math]::Round($minText,2)):1 minAccent=$([Math]::Round($minIcon,2)):1 (Daily JS+SVG valid, 0 collateral edits)"
        }
    } finally {
        Remove-Item -Recurse -Force $jsCheckDir -ErrorAction SilentlyContinue
    }

    # Every ordered pair, including rapid returns to a palette used a moment ago.
    $pairs = 0
    foreach ($from in $themes) {
        foreach ($to in $themes) {
            foreach ($choice in $from,$to) {
                if ($applyAll.Invoke($null,@($testHive,$choice)) -ne 0 -or
                    !$allMatches.Invoke($null,@($testHive,$choice))) { throw "Incomplete Windhawk transition $from -> $to" }
            }
            $pairs++
        }
    }
    "PASS $pairs Windhawk theme transitions across six mods"

    # Test disabled optional mod does not block others.
    $feMod = $testHive.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods\windows-11-file-explorer-styler', $true)
    $feMod.SetValue('Disabled', 1)
    $rcDis = $applyAll.Invoke($null, @($testHive, 'MapleSunset'))
    $feMod.SetValue('Disabled', 0)
    $feMod.Dispose()
    if ($rcDis -ne 0) { throw "Disabled optional mod blocked ApplyAll ($rcDis)" }

    # Test conflicting rule in Explorer refuses to write and returns 3.
    $feSet = $testHive.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods\windows-11-file-explorer-styler\Settings', $true)
    $oldTarget = $feSet.GetValue('controlStyles[5].target')
    $feSet.SetValue('controlStyles[5].target', 'CustomUserTarget')
    $rcConf = $applyAll.Invoke($null, @($testHive, 'TokyoNight'))
    $kept = $feSet.GetValue('controlStyles[5].target')
    $feSet.SetValue('controlStyles[5].target', $oldTarget)
    $feSet.Dispose()
    if ($rcConf -ne 3 -or $kept -ne 'CustomUserTarget') { throw "Conflict guard failed ($rcConf, $kept)" }

    $tray = $testHive.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods\windows-11-taskbar-styler\Settings',$true)
    try {
        foreach ($slot in 'controlStyles[15].target','controlStyles[15].styles[0]') {
            $old = $tray.GetValue($slot)
            $tray.SetValue($slot,'CustomUserRule')
            if ($applyAll.Invoke($null, @($testHive,'MapleDusk')) -ne 3 -or $tray.GetValue($slot) -cne 'CustomUserRule') {
                throw "Tray icon conflict at $slot"
            }
            $tray.SetValue($slot,$old)
        }
    } finally { $tray.Dispose() }

    # A user rule in a proposed notification slot must never be overwritten.
    $ns = $testHive.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods\windows-11-notification-center-styler\Settings',$true)
    try {
        foreach ($slot in 'controlStyles[10].target','controlStyles[11].styles[0]','controlStyles[12].styles[1]') {
            $old = $ns.GetValue($slot)
            $ns.SetValue($slot,'CustomUserRule')
            if ($applyAll.Invoke($null, @($testHive,'MapleDusk')) -ne 3 -or $ns.GetValue($slot) -cne 'CustomUserRule') {
                throw "Notification collision at $slot"
            }
            $ns.SetValue($slot,$old)
        }
    } finally { $ns.Dispose() }

    # Missing settings on an enabled mod are not evidence of a successful refresh.
    $firstMismatch = $wp.GetMethod('FirstMismatch',[Reflection.BindingFlags]'NonPublic,Static')
    if ($firstMismatch) {
        foreach ($mod in $mods) {
            $path = if ($mod -in $writableMods) { "SOFTWARE\Windhawk\Engine\ModsWritable\$mod\LocalStorage" }
                    else { "SOFTWARE\Windhawk\Engine\Mods\$mod\Settings" }
            $testHive.DeleteSubKeyTree($path)
            if ($allMatches.Invoke($null,@($testHive,'MapleDusk')) -or
                $firstMismatch.Invoke($null,@($testHive,'MapleDusk')) -ne $mod) { throw "Missed unavailable settings for $mod" }
            $source = [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($path)
            $copy = $testHive.CreateSubKey($path)
            try { Copy-Key $source $copy } finally { $source.Dispose(); $copy.Dispose() }
            if ($applyAll.Invoke($null,@($testHive,'MapleDusk')) -ne 0) { throw "Restore failed for $mod" }
        }
        'PASS enabled mod with unavailable settings identified for each of the six mods'
    }

    # Test unknown theme rejected cleanly.
    $rejected = $false
    try { $null = $applyAll.Invoke($null, @($testHive, 'NotARealTheme')) } catch {
        if ($_.Exception.InnerException -is [ArgumentOutOfRangeException]) { $rejected = $true }
    }
    if (!$rejected) { throw 'Unknown theme was not rejected' }

    # Test custom non-Maple webContentCustomJs is left untouched.
    $smSet = $testHive.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods\windows-11-start-menu-styler\Settings', $true)
    $origJs = $smSet.GetValue('webContentCustomJs')
    $customJs = '// user custom script'
    $smSet.SetValue('webContentCustomJs', $customJs)
    $rcCust = $applyAll.Invoke($null, @($testHive, 'PepsiLight'))
    $afterJs = $smSet.GetValue('webContentCustomJs')
    $smSet.SetValue('webContentCustomJs', $origJs)
    $origCss = $smSet.GetValue('webContentStyles[0].styles[0]')
    $smSet.SetValue('webContentStyles[0].styles[0]', 'color: orange')
    if ($applyAll.Invoke($null, @($testHive, 'TokyoNight')) -ne 3 -or
        $smSet.GetValue('webContentStyles[0].styles[0]') -cne 'color: orange') {
        throw 'Custom Search text color was overwritten'
    }
    $smSet.SetValue('webContentStyles[0].styles[0]', $origCss)
    $smSet.SetValue('controlStyles[0].styles[1]', 'Foreground=Orange')
    if ($applyAll.Invoke($null, @($testHive, 'TokyoNight')) -ne 3 -or
        $smSet.GetValue('controlStyles[0].styles[1]') -cne 'Foreground=Orange') {
        throw 'Custom Start label color was overwritten'
    }
    $smSet.Dispose()
    if ($rcCust -ne 0 -or $afterJs -ne $customJs) { throw "Custom JS was overwritten ($rcCust)" }

    'PASS disabled optional mod, conflict refusal, unknown theme rejection, custom Daily JS preservation'
} finally {
    $testHive.Dispose()
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($testRootPath)
}
