# Exercise the compiled helper on a throwaway, non-admin copy of the Blob profile.
param([Parameter(Mandatory)][string]$Helper)
$ErrorActionPreference='Stop'
$source=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey('SOFTWARE\Windhawk\Engine\Mods\windows-11-taskbar-styler\Settings')
if(!$source -or $source.GetValue('theme') -ne 'Blob'){throw 'Expected the Maple Blob profile.'}
$type=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Helper).Path)).GetType('MapleBar.TaskbarPalette')
$apply=$type.GetMethod('Apply',[Reflection.BindingFlags]'NonPublic,Static')
$testPath='Software\MapleBarTest-'+[guid]::NewGuid().ToString('N')
$mod=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($testPath)
$settings=$mod.CreateSubKey('Settings')
function Measure-Luminance([string]$Hex) {
    $rgb=$Hex.Substring($Hex.Length-6)
    $linear=foreach($i in 0,2,4){
        $c=[Convert]::ToInt32($rgb.Substring($i,2),16)/255.0
        if($c -le 0.04045){$c/12.92}else{[Math]::Pow((($c+0.055)/1.055),2.4)}
    }
    $linear[0]*0.2126+$linear[1]*0.7152+$linear[2]*0.0722
}
try{
    $mod.SetValue('SettingsChangeTime',0)
    $mod.SetValue('Disabled',0)
    foreach($n in $source.GetValueNames()){$settings.SetValue($n,$source.GetValue($n),$source.GetValueKind($n))}
    foreach($name in 'MapleSunset','MapleDusk','SakuraLight','SakuraDark','TokyoNight','PepsiLight','CocaColaDark','IcedCappLight','EspressoDark','LemonadeLight','PoisonDartFrog'){
        $last=$mod.GetValue('SettingsChangeTime')
        if($apply.Invoke($null,@($mod,$name)) -ne 0 -or $mod.GetValue('SettingsChangeTime') -eq $last){throw "Switch failed on $name"}
        $last=$mod.GetValue('SettingsChangeTime')
        if($apply.Invoke($null,@($mod,$name)) -ne 0 -or $mod.GetValue('SettingsChangeTime') -ne $last){throw 'Repeated choice triggered a reload.'}
        foreach($n in $source.GetValueNames()){
            if($n -match '^themeResourceVariables\[(\d|1[0-5])\]$|^controlStyles\[14\]\.(target|styles\[0\])$'){continue}
            if($settings.GetValue($n) -cne $source.GetValue($n)){throw "Unrelated change to $n"}
        }
        $min=100
        foreach($i in 0,2,4){
            $bg=Measure-Luminance $settings.GetValue("themeResourceVariables[$i]")
            foreach($j in 8,10){
                $fg=Measure-Luminance $settings.GetValue("themeResourceVariables[$j]")
                $min=[Math]::Min([double]$min,([Math]::Max($bg,$fg)+0.05)/([Math]::Min($bg,$fg)+0.05))
            }
        }
        if($min -lt 4.5){throw "Low text contrast on $name"}
        "$name passed, lowest clock or date contrast $([Math]::Round($min,2)) to 1 on the gradient stops"
    }
    $mod.SetValue('Disabled',1)
    if($apply.Invoke($null,@($mod,'MapleSunset')) -ne 2){throw 'Did not respect disabled mod.'}
    $mod.SetValue('Disabled',0)
    foreach($key in 'theme','controlStyles[14].target','controlStyles[14].styles[0]','themeResourceVariables[15]'){
        $old=$settings.GetValue($key)
        $settings.SetValue($key,'custom')
        if($apply.Invoke($null,@($mod,'MapleSunset')) -ne 3 -or $settings.GetValue($key) -ne 'custom'){throw "Conflict on $key"}
        $settings.SetValue($key,$old)
    }
    $rejected=$false
    try{$null=$apply.Invoke($null,@($mod,'Unrecognized'))}catch [ArgumentOutOfRangeException]{$rejected=$true}
    if(!$rejected -or $mod.GetValue('SettingsChangeTime') -ne $last){throw 'Unsafe input accepted.'}
    'PASS disabled, conflicting settings, unknown selection, unchanged replays and unrelated values'
}finally{
    $settings.Dispose()
    $mod.Dispose()
    $source.Dispose()
    [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($testPath)
}
