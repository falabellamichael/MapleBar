$ErrorActionPreference = 'Stop'
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$shell = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -find Common7\Tools\Launch-VsDevShell.ps1
if (!$shell) { throw 'Visual Studio C++ tools are required for the tray pixel test.' }
& $shell -Arch amd64 -HostArch amd64 -SkipAutomaticLocation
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
    & cl.exe /nologo /EHsc /std:c++20 "/I$dir" "/Fo$dir\tray-test.obj" "/Fe$dir\tray-test.exe" "$PSScriptRoot\TrayContrast.cpp"
    if ($LASTEXITCODE) { throw 'Tray pixel test compilation failed.' }
    & "$dir\tray-test.exe"
    if ($LASTEXITCODE) { throw "Tray pixel test failed with exit code $LASTEXITCODE." }
} finally {
    Remove-Item -LiteralPath "$dir\tray-pixels.inc","$dir\tray-test.exe","$dir\tray-test.obj" -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $dir -ErrorAction SilentlyContinue
}
