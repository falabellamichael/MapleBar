# Install only the official Windows x64 clpeak CLI and its license for Maple.
# This optional step does not run a workload or change any tuning settings.
[CmdletBinding()]
param([string]$Archive)
$ErrorActionPreference='Stop'
$release='clpeak-3.1.1-windows-AMD64'
$folder=Join-Path $env:LOCALAPPDATA 'Programs\MapleBar\Benchmark'
$files=@{
    'bin/clpeak.exe'='963C9C8F3E97DF63D2BBB24D658E1B910D86E595EF09A0AB3219BEDB8CE85700'
    'share/clpeak/LICENSE'='230184F60BAE2FEAF244F10A8BAC053C8FF33A183BCC365B4D8B876D2B7F4809'
}
$download=$null
try{
    if(!$Archive){
        $download=[IO.Path]::GetTempFileName()
        Invoke-WebRequest -Uri "https://github.com/krrishnarraj/clpeak/releases/download/3.1.1/$release.zip" -OutFile $download -TimeoutSec 60
        $Archive=$download
    }
    if((Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash -ne '30AB92526CD5B5605AD4DCCFAE7CDBA856DCB40F5E3637F54E5054D4EBFFBF90'){
        throw 'Unexpected clpeak archive digest.'
    }
    $null=New-Item -ItemType Directory -Path $folder -Force
    $zip=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Archive).Path)
    try{
        foreach($name in $files.Keys){
            $dest=Join-Path $folder ([IO.Path]::GetFileName($name))
            if(!(Test-Path -LiteralPath $dest)){
                [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry("$release/$name"),$dest)
            }
            if((Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -ne $files[$name]){
                throw "Different file at $dest. Inspect it before replacing it."
            }
        }
    }finally{$zip.Dispose()}
    "Verified clpeak 3.1.1 in $folder"
}finally{
    if($download -and (Test-Path -LiteralPath $download)){Remove-Item -LiteralPath $download}
}
