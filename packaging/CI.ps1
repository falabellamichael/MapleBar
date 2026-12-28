#Requires -Version 7.2
# GitHub-hosted Windows build. The local checkpoint build keeps the audio test.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or !$env:RUNNER_TEMP) { throw 'Use blood/Build.ps1 for local builds.' }
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
$history = @(Get-Content -LiteralPath "$env:RUNNER_TEMP\releases.txt")
$package = Get-Content -Raw -LiteralPath blood/package.blood
if ($package -notmatch '(?m)^\s*version: "([0-9]+\.[0-9]+\.[0-9]+)"\s*$') { throw 'Invalid app version.' }
$version = $Matches[1]
if ($history -contains "v$version") { throw "v$version already exists. Bump blood/package.blood and blood/web.blood in this PR." }
if (!(Get-Content -Raw blood/web.blood).Contains('"MapleBar/' + $version + '"')) { throw 'Update the HTTP client version.' }
if ($package -notmatch 'toolchain: "0\.0\.23"') { throw 'Review the compiler download and hash when changing the pin.' }

# Count published installers, never CI attempts. The main build recalculates the
# label after merge, even when another PR was tested in the same month.
$month = [DateTime]::UtcNow.ToString('yy.MM', [cultureinfo]::InvariantCulture)
$revision = 1
foreach ($entry in $history) {
    if ($entry -match ('^Maple-Bar-Blood-' + [regex]::Escape($month) + '\.(\d{2})-Windows-x64\.zip$')) {
        $revision = [math]::Max($revision, [int]$Matches[1] + 1)
    }
}
if ($revision -gt 99) { throw 'All 99 installer revisions for this UTC month have been used.' }
$label = '{0}.{1:D2}' -f $month,$revision
$display = $label.Replace('.','/')
Write-Host "Maple Bar v$version · $display"

function Get-VerifiedArchive([string]$Uri, [string]$Hash, [string]$Name) {
    $zip = Join-Path $env:RUNNER_TEMP "$Name.zip"
    Invoke-WebRequest -Uri $Uri -OutFile $zip -MaximumRetryCount 2
    if ((Get-FileHash -LiteralPath $zip).Hash -ne $Hash) { throw "Bad checksum for $Name" }
    return $zip
}

$compiler = Get-VerifiedArchive 'https://github.com/anomalyco/blood/releases/download/v0.0.23/blood-0.0.23-windows-x86_64.zip' '5db3eb5c56217271f373b0000e5e6f8943a2eb22bf043af9d9da8aa95a2869dc' 'blood-sdk'
$sdk = Join-Path $env:RUNNER_TEMP 'blood-sdk'
[IO.Compression.ZipFile]::ExtractToDirectory($compiler,$sdk)
$bins = @(Get-ChildItem $sdk -Recurse -File -Filter blood.exe | Where-Object { $_.Directory.Name -eq 'bin' })
if ($bins.Count -ne 1) { throw 'Unexpected Blood archive layout.' }
$env:PATH = "$($bins[0].DirectoryName);$env:PATH"
$env:BLOOD_NO_VERDICT_CACHE = '1'
$banner = blood --version
if ($LASTEXITCODE -or $banner -notmatch '^blood 0\.0\.23 ') { throw 'Unexpected Blood compiler.' }
Write-Host $banner
$compact = Get-VerifiedArchive 'https://github.com/falabellamichael/MapleBar/releases/download/v0.3.3/Maple-Bar-Compact-Windows-x64.zip' '1a9675204d927561eb64319a7b6dd9865d99009ca15f97ade33a4bdd5f96d4e0' 'maple-gpu'
$archive = [IO.Compression.ZipFile]::OpenRead($compact)
try {
    $helper = @($archive.Entries | Where-Object { $_.FullName.Replace('\','/') -eq 'Maple Bar/Files/MapleGpu.exe' })
    if ($helper.Count -ne 1) { throw 'Missing GPU helper.' }
    [IO.Compression.ZipFileExtensions]::ExtractToFile($helper[0], (Join-Path $root 'native\MapleGpu.exe'))
} finally { $archive.Dispose() }

& dotnet build .\MapleBar.csproj -c Release -m:1 -p:UseSharedCompilation=false -v:q --nologo
if ($LASTEXITCODE) { throw 'Classic desktop build failed.' }
& .\blood\Build.ps1 -Hosted
$path = Join-Path $root 'artifacts\release'
$null = New-Item -ItemType Directory -Path $path
$name = "Maple-Bar-Blood-$label-Windows-x64.zip"
$zip = Join-Path $path $name
& .\packaging\Build.ps1 -Blood -InstallerLabel $display -Destination $zip
$digest = (Get-FileHash -LiteralPath $zip).Hash.ToLowerInvariant()
"$digest  $name" | Set-Content -LiteralPath "$path\SHA256SUMS.txt" -Encoding ascii
@"
**[Download Maple Bar $display for Windows 11 x64](https://github.com/$env:GITHUB_REPOSITORY/releases/download/v$version/$name)**

This unsigned ZIP includes the native Blood desktop and per-user installer. Compare its SHA-256 with SHA256SUMS.txt. Save chats and drafts before quitting Maple. Use the old installer to remove a previous build. Extract the complete archive, keep Files beside Install Maple Bar.exe and choose **Install and open**.

If you already use Maple Windhawk sync, run **Update Maple colors.cmd** in the extracted folder, approve the Windows prompt and select your theme again. See **Guide\README.md** for optional RustyFiles repair instructions.

Windows and app colors now switch together so Start and the taskbar can choose matching app icons. For fixed monochrome notification icons, **Guide\Maple-Tray** includes an optional Windhawk mod in source form. The installer does not enable it.

[Install and configure Maple](https://github.com/$env:GITHUB_REPOSITORY/blob/v$version/README.md#install-maple-bar) · [Native edition guide](https://github.com/$env:GITHUB_REPOSITORY/blob/v$version/blood/README.md)
"@ | Set-Content -LiteralPath "$path\notes.md" -Encoding utf8NoBOM
"label=$label","version=$version" | Add-Content -LiteralPath $env:GITHUB_OUTPUT -Encoding utf8NoBOM
