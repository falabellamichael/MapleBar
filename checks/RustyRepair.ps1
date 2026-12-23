#Requires -Version 7.2
# Exercise a release kit in a new disposable profile. No live process is a target.
param(
    [Parameter(Mandatory)][string]$Kit,
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$Work
)
$ErrorActionPreference='Stop'
$exe=Join-Path $Kit 'Payload\rustyfiles.exe'
$script=Join-Path $Kit 'Repair-MapleDock.ps1'
$patched=(Get-FileHash -LiteralPath $exe).Hash
if($patched -notin (Get-Content -LiteralPath $script|ForEach-Object {
    if($_ -match "published133 = '([A-F0-9]{64})'"){$Matches[1]}
})){throw 'Repair executable is not pinned in the launcher'}
$stock='D777C1853EC20584FB5275BCCE94FF44EC20DD4DFAF4873E9951732961FF8FA4'
$fixture=Join-Path $Work ("case-"+[guid]::NewGuid().ToString('N'))
$portable=Join-Path $fixture 'Programs\RustyFiles'
$bin=Join-Path $portable 'current\rustyfiles.exe'
$cfg=Join-Path $portable 'data\settings.toml'
$old=$env:LOCALAPPDATA
function Test-Case([string]$label,[string]$answer,[string]$expected,[bool]$ok=$true){
    $message=$answer | & powershell.exe -NoLogo -NoProfile -File $script -Repair 2>&1 | Out-String
    if(($LASTEXITCODE -eq 0) -ne $ok -or !$message.Contains($expected)){
        throw "$label failed. $message"
    }
    Write-Output "PASS $label"
}
try{
    New-Item -ItemType Directory -Path "$portable\current","$portable\data","$portable\packages"|Out-Null
    $env:LOCALAPPDATA=(Resolve-Path -LiteralPath $fixture).Path
    $zip=[IO.Compression.ZipFile]::OpenRead($Package)
    try{[IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('lib/app/rustyfiles.exe'),$bin)}
    finally{$zip.Dispose()}
    if((Get-FileHash $bin).Hash -ne $stock){throw 'Expected the original RustyFiles 1.3.3 Windows x64 release'}
    Set-Content $cfg -Value @('auto_update = true','dock_autohide = true','theme_folder = "Pepsi Light"')
    Set-Content "$portable\data\dock-pins.json" '[]'
    $tracked=@($cfg,"$portable\data\dock-pins.json")
    $before=@(Get-FileHash -LiteralPath $tracked).Hash
    Test-Case 'Missing portable marker' 'NO' 'Portable RustyFiles installation not found' $false
    New-Item -ItemType File -Path "$portable\.portable"|Out-Null
    $realScript=$script
    $badKit=Join-Path $fixture 'Changed kit'
    New-Item -ItemType Directory -Path "$badKit\Payload"|Out-Null
    Copy-Item -LiteralPath $script,"$Kit\RustyFiles-Maple-appearance.patch" -Destination $badKit
    $script=Join-Path $badKit 'Repair-MapleDock.ps1'
    Set-Content "$badKit\Payload\rustyfiles.exe" 'damaged'
    Test-Case 'Modified download' 'YES' 'bundled repair failed verification' $false
    Add-Content "$badKit\RustyFiles-Maple-appearance.patch" 'damaged'
    Test-Case 'Modified patch' 'YES' 'patch has changed' $false
    $script=$realScript
    Test-Case 'Clean cache with offline payload, cancellation' 'NO' 'No applications restarted'
    if((Get-FileHash $bin).Hash -ne $stock){throw 'Cancelled repair changed the installation'}
    Copy-Item -LiteralPath $Package -Destination "$portable\packages\rustyfiles-1.3.3-full.nupkg"
    [IO.File]::AppendAllText($bin,'different build')
    Test-Case 'Unknown executable' 'YES' 'Unrecognized custom build' $false
    $zip=[IO.Compression.ZipFile]::OpenRead($Package)
    try{[IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('lib/app/rustyfiles.exe'),$bin,$true)}
    finally{$zip.Dispose()}
    New-Item -ItemType Directory -Path "$portable\data\jobs" | Out-Null
    Set-Content "$portable\data\jobs\test" 'busy'
    Test-Case 'Outstanding file operations' 'YES' 'Finish outstanding' $false
    if((Get-FileHash $bin).Hash -ne $stock){throw 'Busy installation changed'}
    Remove-Item -LiteralPath "$portable\data\jobs\test"
    Test-Case 'Confirmed repair' 'YES' 'Repaired RustyFiles 1.3.3'
    if((Get-FileHash $bin).Hash -ne $patched){throw 'Incorrect installed executable'}
    $backups=@(Get-FileHash "$fixture\MapleBar\DockRepair\backup-*\rustyfiles.exe")
    if($backups.Count -ne 1 -or $backups[0].Hash -ne $stock){throw 'Missing backup'}
    Test-Case 'Repeated repair' 'YES' 'No restart needed'
    if(Compare-Object $before @(Get-FileHash -LiteralPath $tracked).Hash){throw 'Profile or pins changed'}
    'PASS backup, pins and auto-update preserved'
}finally{$env:LOCALAPPDATA=$old}
