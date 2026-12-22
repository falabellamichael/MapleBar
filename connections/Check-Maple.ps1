# File presence and opt-in flags only. Do not open account stores or start applications.
$local = $env:LOCALAPPDATA
$roaming = $env:APPDATA
$services = Join-Path $local 'SignalREACH\accounts-service\service'
$rusty = Join-Path $local 'Programs\RustyFiles'
$paths = [ordered]@{
    'Maple installed' = "$local\Programs\MapleBar\MapleBar.exe"
    'Node.js' = "$env:ProgramFiles\nodejs\node.exe"
    'AI Panel bridge' = "$local\Vivaldi-AI-Chat\bridge\server.js"
    'Maple browser page' = "$local\Vivaldi-AI-Chat\maple-connect.html"
    'Vivaldi bridge store' = "$roaming\vivaldi-ai-panel\bridge-store.json"
    'Vivaldi notes' = "$local\Vivaldi\User Data\Default\Notes"
    'Vivaldi calendar' = "$local\Vivaldi\User Data\Default\Calendar"
    'OpenCode auth store' = "$env:USERPROFILE\.local\share\opencode\auth.json"
    'Maple Cohere key file' = "$local\MapleBar\cohere.dpapi"
    'Spotify adapter' = "$local\opencode-spotify\server.mjs"
    'Spotify CLI' = "$local\Microsoft\WindowsApps\spotify_cli.exe"
    'REACH web adapter' = "$services\web-tool.mjs"
    'REACH Discord tools' = "$services\discord-tool.mjs"
    'REACH Discord gateway' = "$services\discord-chat.mjs"
    'Radeon helper' = "$local\Programs\MapleBar\MapleGpu.exe"
    'RustyFiles portable marker' = "$rusty\.portable"
    'RustyFiles profile' = "$rusty\data\settings.toml"
    'Windhawk helper' = "$env:ProgramFiles\MapleBarTaskbar\MapleTaskbar.exe"
}
foreach($p in $paths.GetEnumerator()){
    $state = if(Test-Path -LiteralPath $p.Value -PathType Leaf){'found'}else{'absent'}
    '{0,-30} {1}' -f $p.Key,$state
}
$maple = Get-ItemProperty -LiteralPath 'HKCU:\Software\MapleBar' -ErrorAction SilentlyContinue
"Windows color sync: $($maple.SyncWindowsColors -ne 0)"
"RustyFiles sync: $($maple.SyncRustyFiles -eq 1)"
"Windhawk sync allowed: $($maple.SyncWindhawk -ne 0)"
"Maple work area requested in this session: $($env:RUSTYFILES_SET_WORKAREA -eq '0')"
foreach($mod in 'windows-11-taskbar-styler','windows-11-file-explorer-styler',
    'windows-11-notification-center-styler','windows-11-start-menu-styler',
    'dynamic-island-for-windows','mac-island-dock'){
    $key = "HKLM:\SOFTWARE\Windhawk\Engine\Mods\$mod"
    $info = Get-ItemProperty -LiteralPath $key -ErrorAction SilentlyContinue
    $state = if(!$info){'not detected'}elseif($info.Disabled -eq 0){'enabled'}else{'disabled or unknown'}
    if($mod -eq 'windows-11-taskbar-styler' -and $info){
        $settings = Get-ItemProperty -LiteralPath "$key\Settings" -ErrorAction SilentlyContinue
        $state += ", Blob selected: $($settings.theme -eq 'Blob')"
    }
    "$mod  $state"
}
'Presence does not verify authentication, mod compatibility or a live connection.'
