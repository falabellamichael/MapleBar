param([string]$Compiler = 'clang++')
$ErrorActionPreference = 'Stop'
$mod = Join-Path $PSScriptRoot '..\themes\Windhawk\Maple-Tray\maple-tray-contrast.wh.cpp'
$source = [IO.File]::ReadAllText($mod)
# Compile the two pure functions from the single-file mod without requiring
# Windhawk or a running Explorer session on hosted runners.
$parts = [regex]::Matches($source, '(?ms)^(?:int TrayInk|void PaintInputPixels)\(.*?^\}')
if ($parts.Count -ne 2) { throw 'Expected two tray pixel functions.' }
$dir = Join-Path ([IO.Path]::GetTempPath()) ('MapleTray-' + [guid]::NewGuid())
$null = New-Item -ItemType Directory -Path $dir
try {
    [IO.File]::WriteAllText("$dir\tray-pixels.inc", ($parts.Value -join [Environment]::NewLine))
    $flags = @('-std=c++20', "-I$dir")
    if ((& $Compiler -dumpmachine) -match 'mingw|windows-gnu') { $flags += '-static' }
    & $Compiler @flags "$PSScriptRoot\TrayContrast.cpp" -o "$dir\tray-test.exe"
    if ($LASTEXITCODE) { throw 'Tray pixel test compilation failed.' }
    & "$dir\tray-test.exe"
    if ($LASTEXITCODE) { throw "Tray pixel test failed with exit code $LASTEXITCODE." }
} finally {
    Remove-Item -LiteralPath "$dir\tray-pixels.inc","$dir\tray-test.exe" -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $dir -ErrorAction SilentlyContinue
}
