#requires -Version 5.1
<#
  Checks the local portable RustyFiles install by default. -Repair is manual.
  -CheckPatch verifies the release tag and patch without touching the installation.
  Run this script as this desktop's regular user in a fresh PowerShell process.
#>
[CmdletBinding(DefaultParameterSetName='Repair')]
param(
    [Parameter(ParameterSetName='Repair')][switch]$Repair,
    [Parameter(ParameterSetName='Check',Mandatory)][switch]$CheckPatch,
    [Parameter(ParameterSetName='Check')][ValidatePattern('^\d+\.\d+\.\d+$')][string]$SourceVersion
)
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:LOCALAPPDATA 'Programs\RustyFiles'
$live = Join-Path $root 'current\rustyfiles.exe'
$state = Join-Path $env:LOCALAPPDATA 'MapleBar\DockRepair'
$patch = Join-Path $PSScriptRoot 'RustyFiles-Maple-appearance.patch'
$patchHash = 'BEBD89996453754AC10178236DF34B22BAD8980AF9AE7B808709C7436C77922C'
$revisions = @{
    '1.3.4' = '2b7940947639e814be8354182bf47145d4df56d2'
    '1.3.5' = 'f64254b4266e63ea3f983492613996b239dc37a7'
}
$stock134 = 'D9245089D7BD792E18105644F33E765B4066933CC46BEF78004B845292A06CD4'
$published134 = '459A0FC8CF4598E90D5DC73A1D611788D01A7A2037BE05D0CB093D4E9D9F14EC'
$releaseUrl = 'https://github.com/falabellamichael/MapleBar/releases/download/v0.3.3/Maple-RustyFiles-1.3.4-Windows-x64.zip'
$run = [guid]::NewGuid().ToString('N').Substring(0,12)

function Get-HashOfFile($file) { (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash }

function Read-StockHash($package) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($package)
    try {
        $entry = $zip.GetEntry('lib/app/rustyfiles.exe')
        if (!$entry) { throw 'Unexpected RustyFiles update package format.' }
        $stream = $entry.Open()
        try { (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
        finally { $stream.Dispose() }
    } finally { $zip.Dispose() }
}

# Use only the pinned executable. Never run a script from the downloaded archive.
function Get-ReleaseBuild {
    $local = Join-Path $PSScriptRoot 'Payload\rustyfiles.exe'
    if (Test-Path -LiteralPath $local) {
        if ((Get-HashOfFile $local) -ne $published134) { throw 'The bundled repair failed verification. Download a fresh copy.' }
        return $local
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $download = Join-Path $state "download-$run.zip"
    $temp = Join-Path $state "verified-$run.tmp"
    $client = New-Object Net.WebClient
    try {
        Write-Host "Downloading the MapleBar repair for RustyFiles 1.3.4 from GitHub..."
        $client.Headers['User-Agent'] = 'MapleBar-RustyFiles-Repair'
        $client.DownloadFile($releaseUrl,$download)
        $zip = [IO.Compression.ZipFile]::OpenRead($download)
        try {
            $entry = $zip.GetEntry('Payload/rustyfiles.exe')
            # Some Windows archivers store the path with a backslash.
            if (!$entry) { $entry = $zip.GetEntry('Payload\rustyfiles.exe') }
            if (!$entry -or $entry.Length -gt 200MB) { throw 'Unexpected repair package.' }
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$temp)
        } finally { $zip.Dispose() }
        if ((Get-HashOfFile $temp) -ne $published134) { throw 'The downloaded repair failed verification.' }
        Copy-Item -LiteralPath $temp -Destination $binary -Force
        return $binary
    } finally {
        $client.Dispose()
        foreach ($file in @($temp,$download)) {
            if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
        }
    }
}

function Get-DockHost {
    Get-CimInstance Win32_Process -Filter "Name='rustyfiles.exe'" | Where-Object {
        $_.ExecutablePath -eq $live -and $_.SessionId -eq (Get-Process -Id $PID).SessionId -and
        $_.CommandLine -match '\s--(dock|shell)(\s|$)'
    }
}

function Test-ManagerCommand([string]$command) {
    # Thumbnail and sound previews are child processes of the manager.
    # Keep unknown roles and active conversions in the safety check.
    return $command -notmatch '\s--(dock|shell|directlook|cursor-blur|snip|shell-probe|shell-restart|thumb-helper|sound-helper)(\s|$)'
}

function Get-FileManager {
    Get-CimInstance Win32_Process -Filter "Name='rustyfiles.exe'" | Where-Object {
        $_.ExecutablePath -eq $live -and $_.SessionId -eq (Get-Process -Id $PID).SessionId -and
        (Test-ManagerCommand $_.CommandLine)
    }
}

function Close-FileManager($manager) {
    # Same session-saving Quit message as the dock. Never kill a busy window.
    $app = Get-Process -Id $manager.ProcessId
    $prefix = "\\.\pipe\rustyfiles-search-$env:USERNAME-"
    $pipes = @([IO.Directory]::GetFiles('\\.\pipe\') | Where-Object { $_.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase) })
    if ($pipes.Count -ne 1) { throw 'Cannot identify the RustyFiles session. Quit it from its own menu and retry.' }
    if (!('MaplePipeOwner' -as [type])) {
        Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
public static class MaplePipeOwner {
    [DllImport("kernel32.dll", SetLastError=true)]
    public static extern bool GetNamedPipeServerProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, out uint id);
}
'@
    }
    $channel = [IO.Pipes.NamedPipeClientStream]::new('.', $pipes[0].Substring(9), [IO.Pipes.PipeDirection]::Out)
    try {
        $channel.Connect(2000)
        [uint32]$owner = 0
        if (![MaplePipeOwner]::GetNamedPipeServerProcessId($channel.SafePipeHandle,[ref]$owner) -or $owner -ne $app.Id) {
            throw 'RustyFiles changed during the repair. Retry after the update finishes.'
        }
        $bytes = [Text.Encoding]::UTF8.GetBytes(([string][char]1) + "quit" + [char]10)
        $channel.Write($bytes,0,$bytes.Length)
        $channel.Flush()
    } finally { $channel.Dispose() }
    if (!$app.WaitForExit(25000)) { throw 'RustyFiles is still busy. No executable was replaced.' }
    Start-Sleep -Seconds 2
}

function Start-FileManager($show) {
    if ($show) {
        Start-Process -FilePath $live -WorkingDirectory (Split-Path $live) -WindowStyle Normal
    } else {
        Start-Process -FilePath $live -WorkingDirectory (Split-Path $live) -WindowStyle Hidden -ArgumentList '--background'
    }
}

function Test-Desktop($exe) {
    $probe = & $exe --shell-probe | Out-String | ConvertFrom-Json
    if ($probe.mode -ne 'beside' -or $probe.shell_window.program -ne 'explorer.exe') {
        throw 'This repair supports the dock running beside Windows Explorer only.'
    }
}

function Invoke-BuildStep([string]$program, [string[]]$arguments) {
    & $program @arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "$program $($arguments[0]) failed. The installed files were left alone." }
}

function New-PatchedSource {
    $source = Join-Path $state "source-$version-$run"
    Write-Host "Checking the official RustyFiles v$version source and Maple patch..."
    # An annotated tag points to a tag object. Resolve it to the commit before checkout.
    $ref = "refs/tags/v$version"
    Invoke-BuildStep git @('init','--quiet',$source)
    Invoke-BuildStep git @('-C',$source,'config','core.longpaths','true')
    Invoke-BuildStep git @('-C',$source,'config','core.autocrlf','false')
    Invoke-BuildStep git @('-C',$source,'fetch','--quiet','--depth=1','--no-tags',
        'https://github.com/gelenmedya/rustyfiles.git',"${ref}:$ref")
    $revision = git -C $source rev-parse --verify "$ref^{commit}"
    if ($LASTEXITCODE -ne 0 -or !$revision -or ($revisions.ContainsKey($version) -and $revision -ne $revisions[$version])) {
        throw "Source tag mismatch for RustyFiles $version. Installed files are unchanged."
    }
    Invoke-BuildStep git @('-C',$source,'checkout','--quiet','--detach',$revision)
    & git -C $source apply --check $patch
    if ($LASTEXITCODE -ne 0) {
        throw "The Maple patch does not fit RustyFiles $version ($revision). Check for a Maple update before retrying. Installed files are unchanged."
    }
    Invoke-BuildStep git @('-C',$source,'apply',$patch)
    Invoke-BuildStep git @('-C',$source,'apply','--reverse','--check',$patch)
    Write-Host "Patch verified against $revision."
    $source
}

function New-TestedDock($source) {
    # Keep build and test processes away from the user's settings and named pipes.
    $vars = @{
        RUSTYFILES_CONFIG_DIR = "$source\test-profile"
        RUSTYFILES_MULTI_INSTANCE = '1'
        RUSTYFILES_NO_DOCK = '1'
        CARGO_PROFILE_FAST_OPT_LEVEL = '2'
        CARGO_BUILD_JOBS = '1'
        CARGO_INCREMENTAL = '0'
        CARGO_TARGET_DIR = "$state\target"
        GIT_CONFIG_COUNT = '1'
        GIT_CONFIG_KEY_0 = 'core.longpaths'
        GIT_CONFIG_VALUE_0 = 'true'
    }
    $saved = @{}
    Push-Location -LiteralPath $source
    try {
        foreach ($key in $vars.Keys) {
            $saved[$key] = [Environment]::GetEnvironmentVariable($key)
            [Environment]::SetEnvironmentVariable($key, $vars[$key])
        }
        New-Item -ItemType Directory -Path $env:RUSTYFILES_CONFIG_DIR -Force | Out-Null
        $flags = @('--locked','--profile','fast','-p','rf-app')
        $guard = Join-Path $source 'scripts\cargo-guard.cmd'
        $cargo = if (Test-Path -LiteralPath $guard) { $guard } else { 'cargo' }
        Invoke-BuildStep $cargo (@('+1.100.1','build') + $flags + @('--bin','rustyfiles'))
        $report = Join-Path $source 'dock-tests.log'
        & $cargo +1.100.1 test @flags --lib -- 'dock::' 'maple_follow_tests::' 'settings::tests::popup_material' 'themes::tests::' 'fluent_menu::tests::' --test-threads=1 | Tee-Object -FilePath $report | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "Dock tests failed. See $report" }
        $passed = @(Select-String -LiteralPath $report -Pattern '^(test )?.*(icon_contrast::tests::|tray_alert_replaces_the_cached_light_picture_even_when_hidden).* \.\.\. ok$')
        if ($passed.Count -lt 5) { throw "Missing Maple icon tests. See $report" }
        $themes = @(Select-String -LiteralPath $report -Pattern 'maple_follow_tests::.* \.\.\. ok$')
        if ($themes.Count -lt 2) { throw "Missing Maple theme tests. See $report" }
        $candidate = Join-Path $env:CARGO_TARGET_DIR 'fast\rustyfiles.exe'
        if ((Get-Item -LiteralPath $candidate).VersionInfo.ProductVersion -ne $version) { throw 'Build version mismatch.' }
        Test-Desktop $candidate
        $candidate
    } finally {
        foreach ($key in $saved.Keys) { [Environment]::SetEnvironmentVariable($key, $saved[$key]) }
        Pop-Location
    }
}

function Assert-Idle {
    $jobs = Join-Path $root 'data\jobs'
    if ((Test-Path -LiteralPath $jobs) -and @(Get-ChildItem -LiteralPath $jobs -Force -File).Count) {
        throw 'Finish outstanding RustyFiles jobs before repairing.'
    }
}

function Install-VerifiedDock($build, $expected) {
    $previous = @(Get-DockHost)
    $managers = @(Get-FileManager)
    if ($managers.Count -gt 1) { throw 'Multiple file managers active. Close extra RustyFiles sessions first.' }
    $show = $managers.Count -and [bool](Get-Process -Id $managers[0].ProcessId).MainWindowHandle
    if ($previous.Count -gt 1) { throw 'Multiple dock hosts found.' }
    Test-Desktop $live
    Assert-Idle
    $backup = Join-Path $state "backup-$version-$run"
    New-Item -ItemType Directory -Path $backup | Out-Null
    $stage = Join-Path $root "current\maple-$run.tmp"
    Copy-Item -LiteralPath $build -Destination $stage
    if ((Get-HashOfFile $stage) -ne $expected -or (Get-HashOfFile $live) -ne $liveHash) {
        throw 'Files changed during repair. No replacement was made.'
    }
    $original = Join-Path $backup 'rustyfiles.exe'
    Assert-Idle
    if ($managers.Count) { Close-FileManager $managers[0] }
    try {
        Assert-Idle
        if ((Get-HashOfFile $live) -ne $liveHash) { throw 'Update in progress.' }
        Move-Item -LiteralPath $live -Destination $original
        if ((Get-HashOfFile $original) -ne $liveHash) { throw 'Update in progress.' }
        Move-Item -LiteralPath $stage -Destination $live
        if ((Get-HashOfFile $live) -ne $expected) { throw 'Installed hash mismatch.' }
        if ($previous.Count -and (Get-DockHost)) {
            $restart = Start-Process -FilePath $live -ArgumentList '--shell-restart' -Wait -WindowStyle Hidden -PassThru
            if ($restart.ExitCode -ne 0) { throw 'The dock did not accept its restart request.' }
            for ($i=0; $i -lt 20; $i++) {
                Start-Sleep -Seconds 1
                $current = @(Get-DockHost)
                if ($current.Count -eq 1 -and $current[0].ProcessId -ne $previous[0].ProcessId) { break }
            }
            Start-Sleep -Seconds 4
            $current = @(Get-DockHost)
            if ($current.Count -ne 1 -or $current[0].ProcessId -eq $previous[0].ProcessId) { throw 'Dock restart failed.' }
            Test-Desktop $live
        }
        if ($managers.Count) { Start-FileManager $show }
        Start-Sleep -Seconds 5
        if ($previous.Count -and !(Get-DockHost)) {
            Start-Process -FilePath $live -ArgumentList '--shell' -WindowStyle Hidden
            Start-Sleep -Seconds 5
        }
        if ($previous.Count -and !(Get-DockHost)) { throw 'Dock did not return.' }
        if ($managers.Count -and !(Get-FileManager)) { throw 'RustyFiles window did not return.' }
    } catch {
        if ((Test-Path -LiteralPath $live) -and (Get-HashOfFile $live) -eq $expected) {
            Move-Item -LiteralPath $live -Destination "$backup\failed.exe"
        }
        if (!(Test-Path -LiteralPath $live)) {
            Move-Item -LiteralPath $original -Destination $live
            if ($previous.Count -and !(Get-DockHost)) {
                Start-Process -FilePath $live -ArgumentList '--dock' -WindowStyle Hidden
            }
        }
        if ($managers.Count -and !(Get-FileManager)) { Start-FileManager $show }
        throw
    }
    Write-Host "Repaired RustyFiles $version. Original saved in $backup."
}

if ((Get-HashOfFile $patch) -ne $patchHash) { throw 'The patch has changed. Repair stopped.' }
if ($CheckPatch -and $SourceVersion) {
    # CI checks release sources without an installation or permission to run the fetched code.
    $version = $SourceVersion
    $null = New-PatchedSource
    return
}
if ($env:RUSTYFILES_CONFIG_DIR -or $env:RUSTYFILES_MULTI_INSTANCE -or $env:RUSTYFILES_NO_DOCK) {
    throw 'Run in a regular desktop session outside the RustyFiles test environment.'
}
if (!(Test-Path -LiteralPath "$root\.portable") -or !(Test-Path -LiteralPath $live -PathType Leaf)) {
    throw 'Portable RustyFiles installation not found.'
}
$version = (Get-Item -LiteralPath $live).VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Unknown RustyFiles version format.' }
$liveHash = Get-HashOfFile $live
if ($CheckPatch) {
    $null = New-PatchedSource
    return
}
$package = "$root\packages\rustyfiles-$version-full.nupkg"
$stock = if (Test-Path -LiteralPath $package) { Read-StockHash $package }
    elseif ($version -eq '1.3.4') { $stock134 }
    else { throw "No matching RustyFiles $version update package. The installation is unchanged." }
$supported = $version -eq '1.3.4' -and $stock -eq $stock134
$cache = Join-Path $state "live-v2-$version-$stock"
$known = if ($supported) { $published134 }
    elseif (Test-Path -LiteralPath "$cache\tested.sha256") { (Get-Content -LiteralPath "$cache\tested.sha256" -Raw).Trim() }
if ($liveHash -eq $known) {
    Write-Host "Maple live themes and the icon fix are installed for RustyFiles $version. No restart needed."
    return
}
if ($liveHash -ne $stock) { throw "Unrecognized custom build of RustyFiles $version. Left untouched." }
if (!$Repair) { Write-Host "RustyFiles $version lacks live refresh. Run with -Repair to restore Maple themes and icons."; return }

if ($version -eq '1.3.4' -and !$supported) { throw 'The 1.3.4 package does not match the tested Windows x64 release.' }
New-Item -ItemType Directory -Path $cache -Force | Out-Null
$binary = Join-Path $cache 'rustyfiles.exe'
if (!$known -or !(Test-Path -LiteralPath $binary) -or (Get-HashOfFile $binary) -ne $known) {
    if ($supported) {
        $candidate = Get-ReleaseBuild
        if ($candidate -ne $binary) { Copy-Item -LiteralPath $candidate -Destination $binary -Force }
    } else {
        Write-Host "No prebuilt repair for $version. A local build runs code from the official RustyFiles tag."
        Write-Host 'Requires Git, Rust 1.100.1 and Windows C++ build tools. Allow 20 minutes or more.'
        if ((Read-Host 'Type BUILD to download the source and run the build and tests') -ne 'BUILD') { return }
        $candidate = New-TestedDock (New-PatchedSource)
        $known = Get-HashOfFile $candidate
        if ($known -eq $stock) { throw 'No patched build produced.' }
        Copy-Item -LiteralPath $candidate -Destination $binary -Force
    }
    Set-Content -LiteralPath "$cache\tested.sha256" -Value $known -Encoding Ascii
}
if ((Get-HashOfFile $binary) -ne $known) { throw 'Cached repair checksum mismatch.' }
if ((Get-Item -LiteralPath $binary).VersionInfo.ProductVersion -ne $version) { throw 'Cached build version mismatch.' }
$answer = Read-Host "Tested RustyFiles $version is ready. Finish file operations. Type YES to restart RustyFiles and its dock"
if ($answer -ne 'YES') { Write-Host 'Repair staged only. No applications restarted.'; return }
Install-VerifiedDock $binary $known
