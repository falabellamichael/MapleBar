#Requires -Version 7.2
[CmdletBinding()]
param([switch]$Dev, [switch]$SkipArt, [switch]$Hosted)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$boot = Join-Path $env:LOCALAPPDATA 'Programs\Blood\env.ps1'
if (Test-Path -LiteralPath $boot) { & $boot }
$native = Join-Path $root 'bin\Blood'
$proof = Join-Path $root 'bin\BloodProof'
$exe = Join-Path $native 'MapleBar.exe'
$art = Join-Path $native 'Art'
$preview = Join-Path $native 'MapleBarPreview.exe'
$priorJobs = $env:BLOOD_JOBS
$priorCpus = $env:DOTNET_PROCESSOR_COUNT
$env:BLOOD_JOBS = '1'
$env:DOTNET_PROCESSOR_COUNT = '1'

function Invoke-MapleBuildTool([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program $($Arguments[0]) exited with status $LASTEXITCODE" }
}

Push-Location -LiteralPath $PSScriptRoot
try {
    [void][IO.Directory]::CreateDirectory($native)
    Invoke-MapleBuildTool 'blood' @('check','--all-errors')
    Invoke-MapleBuildTool 'blood' @('test')
    Invoke-MapleBuildTool 'blood' @('lint')
    Invoke-MapleBuildTool 'dotnet' @('build','..\packaging\BloodReference.csproj','-c','Release',
        '--artifacts-path','..\obj\BloodTools','-o','..\bin\BloodTools','-m:1',
        '-p:UseSharedCompilation=false','-v:q','--nologo')
    if (!$SkipArt) {
        Invoke-MapleBuildTool '..\bin\BloodTools\BloodReference.exe' @('--art',$art)
    }
    foreach ($theme in 0..10) {
        if (!(Test-Path -LiteralPath (Join-Path $art "$theme.atlas") -PathType Leaf)) {
            throw "Theme $theme missing. Rebuild without -SkipArt."
        }
    }
    Copy-Item -LiteralPath '..\Fonts\MapleMono-Bold.ttf','..\Fonts\MapleMono-Regular.ttf' -Destination $native
    Copy-Item -LiteralPath '..\Fonts\LICENSE.txt' -Destination (Join-Path $native 'MapleMono-LICENSE.txt')
    Copy-Item -LiteralPath '..\native\MapleDiscord.mjs','..\native\MapleWeb.mjs','..\native\MapleGpu.exe' -Destination $native
    if ((Get-FileHash -LiteralPath (Join-Path $native 'MapleGpu.exe')).Hash -ne '8218e79ea2264e007a0fed87b68bb2c8a0ddc01fc2c76013f17cb1c66b0a2fe1') {
        throw 'Unexpected MapleGpu.exe. Review the ADLX helper before repinning it.'
    }
    $repair = @('Repair Maple Dock.cmd','Repair-MapleDock.ps1','RustyFiles-Maple-appearance.patch','RustyFiles-LICENSE.txt','README.txt')
    $kit = Join-Path $native 'DockRepair'
    [void][IO.Directory]::CreateDirectory($kit)
    foreach ($name in $repair) {
        Copy-Item -LiteralPath (Join-Path '..\repair\RustyFiles' $name) -Destination $kit -Force
    }
    $build = @('build','maple.main','-o',$exe)
    if ($Dev) { $build += '--dev' }
    Invoke-MapleBuildTool 'blood' $build
    Invoke-MapleBuildTool $exe @('--check',$proof)
    $fixture = Join-Path $proof ("fixture-" + [Guid]::NewGuid().ToString('N'))
    Invoke-MapleBuildTool 'node' @('--disable-warning=ExperimentalWarning','.\Fixture.mjs',$fixture)
    $source = Get-FileHash -LiteralPath (Join-Path $fixture 'Calendar'),(Join-Path $fixture 'Notes')
    Invoke-MapleBuildTool '..\bin\BloodTools\BloodReference.exe' @('--notebook','create',$fixture)
    Invoke-MapleBuildTool $exe @('--fixture',$fixture,$proof)
    Invoke-MapleBuildTool '..\bin\BloodTools\BloodReference.exe' @('--notebook','verify',$fixture)
    foreach ($item in $source) {
        if ((Get-FileHash -LiteralPath $item.Path).Hash -ne $item.Hash) { throw 'Browser data changed' }
    }
    Invoke-MapleBuildTool 'node' @('.\TestBridge.mjs',$exe)
    Invoke-MapleBuildTool $exe @('--test-adapter',(Join-Path $PSScriptRoot 'TestAdapter.mjs'))
    Invoke-MapleBuildTool $exe @('--test-connectors',$fixture,$proof)
    Invoke-MapleBuildTool '..\bin\BloodTools\BloodReference.exe' @('--commands',$fixture)
    Invoke-MapleBuildTool $exe @('--check-commands',$fixture)
    Invoke-MapleBuildTool 'node' @('--test','..\checks\Discord.test.mjs')
    Invoke-MapleBuildTool 'node' @('.\TestDiscord.mjs',$exe)
    # Hosted Windows runners have no physical audio endpoint. Keep the real
    # volume and restoration test in the full local checkpoint build.
    if (!$Hosted) { Invoke-MapleBuildTool '..\bin\BloodTools\BloodReference.exe' @('--audio',$exe) }
    Invoke-MapleBuildTool $exe @('--test-player',(Join-Path $PSScriptRoot 'TestSpotify.mjs'))
    Invoke-MapleBuildTool $exe @('--test-hardware',(Join-Path $PSScriptRoot 'TestHardware.mjs'),(Join-Path $fixture 'GPU-Fixture'))
    Invoke-MapleBuildTool $exe @('--test-shell')
    Invoke-MapleBuildTool $exe @('--probe')
    Invoke-MapleBuildTool '..\bin\BloodTools\BloodReference.exe' @('--preview',$exe)
    # Blood requires a single service-wiring root per package. Stage the same
    # sources with the preview-only root, omitting the integrated CLI entirely.
    $stage = Join-Path $root ("obj\BloodPreview\" + [Guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($stage)
    Get-ChildItem -LiteralPath $PSScriptRoot -File -Filter '*.blood' |
        Where-Object { $_.Name -ne 'main.blood' } |
        Copy-Item -Destination $stage
    Copy-Item -LiteralPath '..\packaging\PreviewMain.blood' -Destination (Join-Path $stage 'main.blood')
    Push-Location -LiteralPath $stage
    try {
        $build = @('build','maple.main','-o',$preview)
        if ($Dev) { $build += '--dev' }
        Invoke-MapleBuildTool 'blood' $build
    } finally { Pop-Location }
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $editbin = if (Test-Path -LiteralPath $vswhere) {
        & $vswhere -latest -products '*' -find 'VC\Tools\MSVC\*\bin\Hostx64\x64\editbin.exe' | Select-Object -First 1
    }
    if ($editbin) {
        Invoke-MapleBuildTool $editbin @('/NOLOGO','/SUBSYSTEM:WINDOWS',$preview)
    } else { Write-Warning 'MSVC editbin unavailable. The preview will also open a console.' }
    Invoke-MapleBuildTool '..\bin\BloodTools\BloodReference.exe' @('--preview',$preview)
    Write-Host "Verified $exe and $preview"
    if (!$Dev -and !$SkipArt) {
        if (!$editbin) { throw 'The desktop payload requires the Windows GUI subsystem.' }
        $desktop = Join-Path $root 'bin\BloodDesktop'
        [void][IO.Directory]::CreateDirectory((Join-Path $desktop 'Art'))
        [void][IO.Directory]::CreateDirectory((Join-Path $desktop 'DockRepair'))
        $files = @('MapleBar.exe','MapleMono-Regular.ttf','MapleMono-Bold.ttf','MapleMono-LICENSE.txt','MapleDiscord.mjs','MapleWeb.mjs','MapleGpu.exe')
        foreach ($name in $repair) { $files += "DockRepair\$name" }
        foreach ($theme in 0..10) {
            foreach ($extension in 'atlas','json','toml') { $files += "Art\$theme.$extension" }
        }
        foreach ($file in $files) {
            Copy-Item -LiteralPath (Join-Path $native $file) -Destination (Join-Path $desktop $file) -Force
        }
        $gui = Join-Path $desktop 'MapleBar.exe'
        Invoke-MapleBuildTool $editbin @('/NOLOGO','/SUBSYSTEM:WINDOWS',$gui)
        Invoke-MapleBuildTool '..\bin\BloodTools\BloodReference.exe' @('--preview',$gui)
        $manifest = [ordered]@{}
        foreach ($file in $files) { $manifest[$file] = (Get-FileHash -LiteralPath (Join-Path $desktop $file)).Hash }
        $manifest | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $desktop 'verified.json') -Encoding utf8NoBOM
        Write-Host "Verified Windows desktop payload. $($files.Count) files."
    }
} finally {
    Pop-Location
    $env:BLOOD_JOBS = $priorJobs
    $env:DOTNET_PROCESSOR_COUNT = $priorCpus
}
