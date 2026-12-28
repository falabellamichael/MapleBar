#Requires -Version 7.2
[CmdletBinding(DefaultParameterSetName='Managed')]
param(
    [Parameter(Mandatory,ParameterSetName='Managed')][string]$SdkRoot,
    [Parameter(ParameterSetName='Managed')][ValidateSet('Offline','Compact')][string[]]$Edition=@('Offline','Compact'),
    [Parameter(Mandatory,ParameterSetName='Blood')][switch]$Blood,
    [Parameter(ParameterSetName='Blood')][switch]$Development,
    [Parameter(ParameterSetName='Blood')][ValidatePattern('^[0-9]{2}/(0[1-9]|1[0-2])/(0[1-9]|[1-9][0-9])$')][string]$InstallerLabel,
    [Parameter(ParameterSetName='Blood')][string]$Destination
)
$ErrorActionPreference='Stop'
$source=Split-Path -Parent $PSScriptRoot
$stage=Join-Path $source ('artifacts\'+[guid]::NewGuid().ToString('N'))
function New-BloodInstaller([string]$Root, [string]$Stage, [string]$Destination, [switch]$Development, [string]$Label) {
    $native = Join-Path $Root 'bin\BloodDesktop'
    $project = Join-Path $Root 'blood'
    $kit = Join-Path $Root 'packaging\BloodSetup'
    $bundle = Join-Path $Stage 'Maple Bar'
    $files = Join-Path $bundle 'Files'
    $code = Join-Path $Stage 'source'
    $proof = Join-Path $Stage 'proof'
    $guide = Join-Path $bundle 'Guide'
    $boot = Join-Path $env:LOCALAPPDATA 'Programs\Blood\env.ps1'
    if (Test-Path -LiteralPath $boot) { & $boot }
    $manifest = Get-Content -LiteralPath (Join-Path $native 'verified.json') -Raw | ConvertFrom-Json -AsHashtable
    $names = @('MapleBar.exe','MapleMono-Regular.ttf','MapleMono-Bold.ttf','MapleMono-LICENSE.txt','MapleDiscord.mjs','MapleWeb.mjs','MapleGpu.exe')
    foreach ($name in 'Repair Maple Dock.cmd','Repair-MapleDock.ps1','RustyFiles-Maple-appearance.patch','RustyFiles-LICENSE.txt','README.txt') { $names += "DockRepair\$name" }
    foreach ($theme in 0..10) { foreach ($extension in 'atlas','json','toml') { $names += "Art\$theme.$extension" } }
    if ($manifest.Count -ne $names.Count) { throw 'Unexpected desktop manifest. Run the full Blood build first.' }
    foreach ($dir in $code,$proof,$guide,$files,(Join-Path $files 'Art'),(Join-Path $files 'DockRepair')) {
        [void][IO.Directory]::CreateDirectory($dir)
    }
    $hashes = foreach ($name in $names) {
        $from = Join-Path $native $name
        $to = Join-Path $files $name
        [IO.File]::Copy($from,$to,$false)
        $digest = (Get-FileHash -LiteralPath $to).Hash
        if ($digest -ne $manifest[$name]) { throw "The desktop build changed at $name" }
        '"'+$digest.ToLowerInvariant()+'"'
    }
    $paths = $names | ForEach-Object { '"'+$_.Replace('\','/')+'"' }
    $pkg = Get-Content -LiteralPath (Join-Path $project 'package.blood') -Raw
    if ($pkg -notmatch 'version: "([0-9.]+)"') { throw 'Missing package version.' }
    $version = $Matches[1]
    if ($Label) { $version = "$version   ·   $Label" }
    # Freeze the allowlist in the executable. Never load paths or expected digests from the extracted ZIP.
    $constants = @('namespace maple',('const RELEASE: str = "'+$version+'"'),"const SETUP_FILES: [str; $($names.Count)] = [$($paths -join ', ')]","const SETUP_HASHES: [str; $($hashes.Count)] = [$($hashes -join ', ')]")
    Set-Content -LiteralPath (Join-Path $code 'setup_manifest.blood') -Value $constants -Encoding utf8NoBOM
    Get-ChildItem -LiteralPath $project -File -Filter '*.blood' | Where-Object Name -notin 'main.blood','package.blood' | Copy-Item -Destination $code
    Get-ChildItem -LiteralPath $kit -File -Filter '*.blood' | Copy-Item -Destination $code
    $pkg.Replace('symbols: [','symbols: ["CreateFileW","SHGetFolderPathW","GetFileAttributesW","CopyFileW","RemoveDirectoryW","AdjustWindowRectExForDpi",') | Set-Content -LiteralPath (Join-Path $code 'package.blood') -Encoding utf8NoBOM
    $exe = Join-Path $bundle 'Install Maple Bar.exe'
    $prior = $env:BLOOD_JOBS
    $env:BLOOD_JOBS='1'
    Push-Location -LiteralPath $code
    try {
        & blood check --all-errors
        if ($LASTEXITCODE) { throw 'Setup check failed' }
        if (!$Development) {
            & blood test
            if ($LASTEXITCODE) { throw 'Setup tests failed' }
            # The shared application sources have their own entry point and full lint gate in blood/Build.ps1.
            $setupSources = @(Get-ChildItem -File -Filter 'setup_*.blood' | Select-Object -ExpandProperty Name)
            & blood lint main.blood @setupSources
            if ($LASTEXITCODE) { throw 'Setup lint failed' }
        }
        $options=@('build','maple.main','-o',$exe)
        if ($Development) { $options += '--dev' }
        & blood @options
        if ($LASTEXITCODE) { throw 'Setup compilation failed' }
    } finally { Pop-Location; $env:BLOOD_JOBS=$prior }
    & $exe --check $proof
    if ($LASTEXITCODE) { throw "Setup checks failed at $LASTEXITCODE" }
    if ($Development) { return }
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $editbin = & $vswhere -latest -products '*' -find 'VC\Tools\MSVC\*\bin\Hostx64\x64\editbin.exe' | Select-Object -First 1
    if (!$editbin) { throw 'MSVC editbin is required for the native installer.' }
    & $editbin /NOLOGO /SUBSYSTEM:WINDOWS $exe
    if ($LASTEXITCODE) { throw 'Unable to configure the setup window.' }
    $sdk = (Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows Kits\Installed Roots').KitsRoot10
    $mt = Get-ChildItem -LiteralPath (Join-Path $sdk 'bin') -Directory | Where-Object Name -Match '^10\.0\.\d+\.0$' |
        Sort-Object { [version]$_.Name } -Descending | ForEach-Object { Join-Path $_.FullName 'x64\mt.exe' } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    if (!$mt) { throw 'Windows SDK manifest tool missing.' }
    & $mt -nologo -manifest (Join-Path $Root 'app.manifest') "-outputresource:$exe;#1"
    if ($LASTEXITCODE) { throw 'Could not embed the asInvoker setup manifest.' }
    Copy-Item -LiteralPath (Join-Path $kit 'START HERE.txt') -Destination $bundle
    if ($Label) { Add-Content -LiteralPath (Join-Path $bundle 'START HERE.txt') -Value "`nMaple Bar $version" -Encoding utf8NoBOM }
    Copy-Item -LiteralPath (Join-Path $project 'README.md'),(Join-Path $Root 'notices\Lucide.txt'),(Join-Path $Root 'notices\ADLX SDK License Agreement.pdf') -Destination $guide
    $trayGuide = New-Item -ItemType Directory -Path (Join-Path $guide 'Maple-Tray')
    $trayFiles = @('maple-tray-contrast.wh.cpp','COPYING','README.md')
    foreach ($file in $trayFiles) {
        Copy-Item -LiteralPath (Join-Path $Root "themes\Windhawk\Maple-Tray\$file") -Destination $trayGuide.FullName
    }
    # The per-user installer never elevates. Existing Windhawk users can update
    # the protected helper separately without importing over their profiles.
    $helper = Join-Path $guide 'MapleTaskbar.exe'
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /target:winexe /platform:x64 /define:TASKBAR_HELPER "/out:$helper" (Join-Path $Root 'TaskbarPalette.cs') (Join-Path $Root 'WindhawkPalette.cs')
    if ($LASTEXITCODE) { throw 'Windhawk helper build failed.' }
    Copy-Item -LiteralPath (Join-Path $Root 'Update-TaskbarSync.ps1') -Destination $guide
    $launcher = 'Update Maple colors.cmd'
    $template = Get-Content -Raw -LiteralPath (Join-Path $kit $launcher)
    $template.Replace('@HELPER_SHA256@',(Get-FileHash -LiteralPath $helper).Hash) | Set-Content -LiteralPath (Join-Path $bundle $launcher) -NoNewline -Encoding ascii
    $zip = Join-Path $Stage 'MapleBar-Blood-Setup.zip'
    $entries = @('Install Maple Bar.exe','START HERE.txt','Guide\README.md','Guide\Lucide.txt','Guide\ADLX SDK License Agreement.pdf')
    $entries += @($launcher,'Guide\Update-TaskbarSync.ps1','Guide\MapleTaskbar.exe')
    $entries += $trayFiles | ForEach-Object { "Guide\Maple-Tray\$_" }
    $entries += $names | ForEach-Object { "Files\$_" }
    $archive = [IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($name in $entries) {
            $inputPath = Join-Path $bundle $name
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$inputPath,('Maple Bar/'+$name.Replace('\','/')))
        }
    } finally { $archive.Dispose() }
    $extract = Join-Path $Stage 'extracted'
    [IO.Compression.ZipFile]::ExtractToDirectory($zip,$extract)
    foreach ($name in $entries) {
        if ((Get-FileHash -LiteralPath (Join-Path $bundle $name)).Hash -ne (Get-FileHash -LiteralPath (Join-Path "$extract\Maple Bar" $name)).Hash) {
            throw "Extracted file mismatch at $name"
        }
    }
    $installer = Join-Path $extract 'Maple Bar\Install Maple Bar.exe'
    $packedHelper = Join-Path $extract 'Maple Bar\Guide\MapleTaskbar.exe'
    if (!(Get-Content -Raw -LiteralPath (Join-Path "$extract\Maple Bar" $launcher)).Contains((Get-FileHash $packedHelper).Hash)) { throw 'Helper pin mismatch.' }
    & (Join-Path $Root 'checks\WindhawkPalette.ps1') -Helper $packedHelper -StartOnly -Art (Join-Path $extract 'Maple Bar\Files\Art')
    if ((Get-FileHash -LiteralPath $exe).Hash -ne (Get-FileHash -LiteralPath $installer).Hash) { throw 'Extracted installer mismatch.' }
    # The linked GUI has no inherited console. Supply stdout for the checker's final report.
    $report = Join-Path $Stage 'setup-check.txt'
    $p = Start-Process -FilePath $installer -ArgumentList @('--check',('"' + (Join-Path $extract 'proof') + '"')) -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput $report
    if ($p.ExitCode) { throw "Extracted installer checks failed at $($p.ExitCode)" }
    $trial = Join-Path $extract 'proof\Test & data'
    $app = Join-Path $trial 'Programs\MapleBar\MapleBar.exe'
    $link = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $trial 'Start menu\Maple Bar.lnk'))
    if ($link.TargetPath -ne $app -or $link.Arguments -or $link.WorkingDirectory -ne (Split-Path -Parent $app) -or
        (Test-Path -LiteralPath (Join-Path $trial 'Startup\Maple Bar.lnk'))) { throw 'The final shortcut validation failed.' }
    foreach ($name in $names) {
        if ((Get-FileHash -LiteralPath (Join-Path $trial "Programs\MapleBar\$name")).Hash -ne $manifest[$name]) { throw "Installed bytes differ at $name" }
    }
    $reference = Join-Path $Root 'bin\BloodTools\BloodReference.exe'
    & $reference --preview $app
    if ($LASTEXITCODE) { throw "Isolated installed desktop check failed at $LASTEXITCODE" }
    if ($Destination) { [IO.File]::Copy($zip,$Destination,$false) }
    Get-FileHash -LiteralPath $zip | Format-List Path,Hash
}

if ($Blood) {
    if ($Destination) {
        $Destination = [IO.Path]::GetFullPath($Destination,$PWD.Path)
        if ([IO.Path]::GetExtension($Destination) -ne '.zip' -or (Test-Path -LiteralPath $Destination)) { throw 'Choose a new .zip destination.' }
    }
    Write-Host "Blood setup stage $stage"
    New-BloodInstaller -Root $source -Stage $stage -Destination $Destination -Development:$Development -Label $InstallerLabel
    return
}
$compiler=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$packs=if($env:NUGET_PACKAGES){$env:NUGET_PACKAGES}else{Join-Path $env:USERPROFILE '.nuget\packages'}
$daily=Join-Path $source 'themes\Windhawk\Maple-Daily'
if(!(Test-Path -LiteralPath "$daily\Maple-Daily.js")){throw 'Build the optional Maple Daily preset as described in README.md before packaging.'}
& pwsh -NoProfile -File "$source\native\Build-Gpu.ps1" -SdkRoot $SdkRoot
if($LASTEXITCODE){throw 'Native build failed'}
$null=New-Item -ItemType Directory -Path $stage -Force
$taskbarHelper="$stage\MapleTaskbar.exe"
& $compiler /nologo /optimize+ /target:winexe /platform:x64 /define:TASKBAR_HELPER "/out:$taskbarHelper" "$source\TaskbarPalette.cs" "$source\WindhawkPalette.cs"
if($LASTEXITCODE){throw 'Taskbar helper build failed'}
foreach($kind in $Edition){
    $bundle="$stage\$kind\Maple Bar"
    $payload="$bundle\Files"
    $guide="$bundle\Guide"
    $pub="$stage\publish-$kind"
    $null=New-Item -ItemType Directory -Path $payload,$guide -Force
    $self=$kind -eq 'Offline'
    $extra=if($self){@('-p:IncludeNativeLibrariesForSelfExtract=true','-p:EnableCompressionInSingleFile=true')}else{@()}
    dotnet publish "$source\MapleBar.csproj" -c Release -r win-x64 --self-contained $self.ToString().ToLowerInvariant() -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o $pub --nologo -v:q @extra
    if($LASTEXITCODE){throw "Publish failed for $kind"}
    $files=[ordered]@{
        'MapleBar.exe'="$pub\MapleBar.exe"
        'MapleGpu.exe'="$pub\MapleGpu.exe"
        'MapleTaskbar.exe'=$taskbarHelper
        'MapleDiscord.mjs'="$pub\MapleDiscord.mjs"
        'MapleWeb.mjs'="$pub\MapleWeb.mjs"
        'Maple Mono License.txt'="$source\Fonts\LICENSE.txt"
        'Lucide License.txt'="$source\notices\Lucide.txt"
        'ADLX SDK License Agreement.pdf'="$source\notices\ADLX SDK License Agreement.pdf"
    }
    if($self){
        $assets=Get-Content -LiteralPath "$source\obj\project.assets.json" -Raw | ConvertFrom-Json -AsHashtable
        $runtime=$assets.project.frameworks.Values | ForEach-Object { $_.downloadDependencies } |
            Where-Object { $_.name -eq 'Microsoft.NETCore.App.Runtime.win-x64' } | Select-Object -First 1
        if($runtime.version -notmatch '^\[([\d.]+),\s*\1\]$'){throw 'Cannot identify the bundled .NET runtime'}
        $ver=$Matches[1]
        $files['.NET License.txt']="$packs\microsoft.netcore.app.runtime.win-x64\$ver\LICENSE.TXT"
        $files['.NET Desktop License.txt']="$packs\microsoft.windowsdesktop.app.runtime.win-x64\$ver\LICENSE"
        $files['.NET Notices.txt']="$packs\microsoft.netcore.app.runtime.win-x64\$ver\THIRD-PARTY-NOTICES.TXT"
    }
    $manifest="$guide\Files.sha256"
    $entries=foreach($item in $files.GetEnumerator()){
        $dest=Join-Path $payload $item.Key
        Copy-Item -LiteralPath $item.Value -Destination $dest
        (Get-FileHash -LiteralPath $dest).Hash+'  '+$item.Key
    }
    [IO.File]::WriteAllLines($manifest,[string[]]$entries,[Text.UTF8Encoding]::new($false))
    $setup="$bundle\Install Maple Bar.exe"
    $flags=@('/nologo','/optimize+','/target:winexe','/platform:x64','/r:Microsoft.CSharp.dll',
        '/r:System.Drawing.dll','/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll',"/win32icon:$source\Maple.ico",
        "/win32manifest:$source\app.manifest","/resource:$manifest,payload.sha256",
        "/resource:$source\docs\images\Maple-Sunset.png,sunset.png")
    if(!$self){$flags+='/define:COMPACT'}
    & $compiler @flags "/out:$setup" "$PSScriptRoot\Install.cs" "$PSScriptRoot\Setup.cs"
    if($LASTEXITCODE){throw 'Setup build failed'}
    $verify=Start-Process -FilePath $setup -ArgumentList '--verify' -WindowStyle Hidden -Wait -PassThru
    if($verify.ExitCode){throw "Payload verification returned $($verify.ExitCode)"}
    # Only ship tracked setup material. No local settings, logs or working directories.
    $paths=git -C $source ls-files -- README.md docs themes Fonts connections Install-Benchmark.ps1 Install-TaskbarSync.ps1 Update-TaskbarSync.ps1 TaskbarPalette.cs WindhawkPalette.cs
    if($LASTEXITCODE -or 'README.md' -notin $paths){throw 'Build the full distribution from a Git checkout.'}
    foreach($rel in ($paths + 'themes/Windhawk/Maple-Daily/Maple-Daily.js')){
        $dest=Join-Path $guide $rel
        $null=New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dest)
        Copy-Item -LiteralPath (Join-Path $source $rel) -Destination $dest
    }
    Copy-Item -LiteralPath "$PSScriptRoot\START HERE.txt" -Destination $bundle
    $zip="$stage\Maple-Bar-$kind-Windows-x64.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($bundle,$zip,[IO.Compression.CompressionLevel]::Optimal,$true)
    $sha=(Get-FileHash -LiteralPath $zip).Hash.ToLowerInvariant()
    "$sha  $([IO.Path]::GetFileName($zip))" | Add-Content -LiteralPath "$stage\SHA256SUMS.txt" -Encoding ascii
    Write-Output $zip
}
