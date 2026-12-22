param([Parameter(Mandatory)][string]$SdkRoot)
$ErrorActionPreference='Stop'
$source=(Resolve-Path -LiteralPath $SdkRoot).Path
if(!(Test-Path -LiteralPath (Join-Path $source 'SDK\Include\ADLX.h'))){throw 'Point SdkRoot to the AMD ADLX 1.4 source checkout.'}
$installer=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs=& $installer -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if(!$vs){throw 'Install the Visual Studio x64 C++ build tools first.'}
& (Join-Path $vs 'Common7\Tools\Launch-VsDevShell.ps1') -Arch amd64 -HostArch amd64 -SkipAutomaticLocation
$build=Join-Path $PSScriptRoot '..\obj\gpu'
$null=New-Item -ItemType Directory -Force -Path $build
$binary=Join-Path $PSScriptRoot 'MapleGpu.exe'
& cl.exe /nologo /O2 /MT /EHsc /std:c++17 /W3 "/I$source" "/Fo$build\MapleGpu.obj" "/Fe$binary" "$PSScriptRoot\MapleGpu.cpp" /link /DYNAMICBASE /NXCOMPAT
if($LASTEXITCODE){throw 'MapleGpu compilation failed.'}
