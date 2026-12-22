[CmdletBinding(SupportsShouldProcess)]
param()
$ErrorActionPreference='Stop'
$root=Join-Path $env:LOCALAPPDATA 'Programs\RustyFiles'
if (!(Test-Path -LiteralPath "$root\.portable" -PathType Leaf) -or
    !(Test-Path -LiteralPath "$root\data\settings.toml" -PathType Leaf)){
    throw 'Open the supported portable RustyFiles installation once, then close it before copying themes.'
}
$names='Maple Sunset','Maple Dusk','Sakura Light','Sakura Dark','Tokyo Night',
    'Pepsi Light','Coca-Cola Dark','Iced Capp Light','Espresso Dark','Lemonade Light','Poison Dart Frog'
foreach($name in $names){
    $from=Join-Path $PSScriptRoot "RustyFiles\$name"
    $to=Join-Path $root "data\themes\$name"
    foreach($rel in 'theme.toml','landscape.png','icons\folder.png'){
        $dest=Join-Path $to $rel
        $file=Join-Path $from $rel
        if(!(Test-Path -LiteralPath $file -PathType Leaf)){throw "Missing theme asset $file"}
        if(Test-Path -LiteralPath $dest){Write-Output "Kept $name / $rel";continue}
        if($PSCmdlet.ShouldProcess($dest,'Copy missing Maple theme file')){
            $null=[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))
            [IO.File]::Copy($file,$dest,$false)
            Write-Output "Added $name / $rel"
        }
    }
}
