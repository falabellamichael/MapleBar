#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SdkRoot,
    [ValidateSet('Offline','Compact')][string[]]$Edition=@('Offline','Compact')
)
$ErrorActionPreference='Stop'
$source=Split-Path -Parent $PSScriptRoot
$stage=Join-Path $source ('artifacts\'+[guid]::NewGuid().ToString('N'))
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
