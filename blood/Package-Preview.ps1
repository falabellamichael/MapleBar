#Requires -Version 7.2
[CmdletBinding()]
param([string]$Destination)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$native = Join-Path $root 'bin\Blood'
$reference = Join-Path $root 'bin\BloodTools\BloodReference.exe'
if (!$Destination) { $Destination = Join-Path $root 'bin\MapleBar-Blood-Preview.zip' }
$destinationPath = [IO.Path]::GetFullPath($Destination, $PWD.Path)
if ([IO.Path]::GetExtension($destinationPath) -ne '.zip') { throw 'Choose a ZIP file name.' }
if (Test-Path -LiteralPath $destinationPath) { throw "The destination already exists. Choose a new file name." }

# Allowlist the portable entry point and its assets. Exclude live profiles,
# the integrated app, debug symbols and the build-only .NET reference.
$files = [ordered]@{
    'MapleBarPreview.exe' = Join-Path $native 'MapleBarPreview.exe'
    'MapleMono-Regular.ttf' = Join-Path $native 'MapleMono-Regular.ttf'
    'MapleMono-Bold.ttf' = Join-Path $native 'MapleMono-Bold.ttf'
    'MapleMono-LICENSE.txt' = Join-Path $native 'MapleMono-LICENSE.txt'
    'START HERE.txt' = Join-Path $PSScriptRoot 'Preview.txt'
}
foreach ($theme in 0..10) { $files["Art/$theme.atlas"] = Join-Path $native "Art\$theme.atlas" }
foreach ($file in $files.Values) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw 'Run blood\Build.ps1 before packaging.' }
}
$trial = Join-Path $root ('bin\BloodProof\package-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($trial)
$zip = Join-Path $trial 'preview.zip'
$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($entry in $files.GetEnumerator()) {
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $entry.Value, $entry.Key)
    }
} finally { $archive.Dispose() }
$unpacked = Join-Path $trial 'extracted'
[IO.Compression.ZipFile]::ExtractToDirectory($zip, $unpacked)
foreach ($entry in $files.GetEnumerator()) {
    $copy = Join-Path $unpacked $entry.Key
    if ((Get-FileHash -LiteralPath $copy).Hash -ne (Get-FileHash -LiteralPath $entry.Value).Hash) {
        throw "Verification failed for $($entry.Key)"
    }
}
& $reference --preview (Join-Path $unpacked 'MapleBarPreview.exe')
if ($LASTEXITCODE -ne 0) { throw "Extracted preview failed with code $LASTEXITCODE" }
[IO.File]::Copy($zip, $destinationPath, $false)
Get-FileHash -LiteralPath $destinationPath | Format-List Path,Hash
