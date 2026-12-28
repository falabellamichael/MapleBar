# Update the fixed palette helper only. The task and its permissions stay in place.
[CmdletBinding(DefaultParameterSetName='Manual')]
param(
    [Parameter(Mandatory,ParameterSetName='Manual')][string]$Helper,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$Sha256,
    [Parameter(Mandatory,ParameterSetName='Manual')][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$PreviousSha256,
    [Parameter(Mandatory,ParameterSetName='Release')][switch]$FromRelease,
    [switch]$ValidateOnly
)
$ErrorActionPreference='Stop'
$me=[Security.Principal.WindowsIdentity]::GetCurrent()
if(![Environment]::Is64BitProcess){throw 'Use 64-bit Windows PowerShell.'}
if($FromRelease){
    $Helper=Join-Path $PSScriptRoot 'MapleTaskbar.exe'
    $installed=Join-Path $env:ProgramFiles 'MapleBarTaskbar\MapleTaskbar.exe'
    if(!(Test-Path -LiteralPath $installed -PathType Leaf)){
        throw 'This optional update is only for existing Maple Windhawk users. No helper was installed.'
    }
    $PreviousSha256=(Get-FileHash -LiteralPath $installed).Hash
    & $PSCommandPath -Helper $Helper -Sha256 $Sha256 -PreviousSha256 $PreviousSha256 -ValidateOnly
    if($ValidateOnly){return}
    if($PreviousSha256 -ne $Sha256){
        $arguments=@('-NoLogo','-NoProfile','-NonInteractive','-File',('"{0}"' -f $PSCommandPath),
            '-Helper',('"{0}"' -f $Helper),'-Sha256',$Sha256,'-PreviousSha256',$PreviousSha256)
        $update=Start-Process -FilePath "$PSHOME\powershell.exe" -ArgumentList $arguments -Verb RunAs -WindowStyle Hidden -PassThru -Wait
        if($update.ExitCode -ne 0 -or (Get-FileHash -LiteralPath $installed).Hash -ne $Sha256){
            throw 'The Maple Windhawk helper update did not complete.'
        }
    }
    'Maple Windhawk helper verified. Choose your Maple theme again to refresh Start and Search.'
    return
}
if(!$ValidateOnly -and !([Security.Principal.WindowsPrincipal]$me).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){
    throw 'Administrator approval is required for the update.'
}
$dir=[IO.Path]::Combine([Environment]::GetFolderPath('ProgramFiles'),'MapleBarTaskbar')
$dest=[IO.Path]::Combine($dir,'MapleTaskbar.exe')
foreach($path in $dir,$dest){
    if([IO.File]::GetAttributes($path) -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link in installed path.'}
}
if((Get-Acl -LiteralPath $dir).Sddl -ne 'O:BAG:BAD:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;0x1200a9;;;BU)'){
    throw 'Unexpected taskbar helper permissions.'
}
$acl=Get-Acl -LiteralPath $dest
# File.Replace can preserve a copy of the inherited rules as explicit rules.
# Allow only the original three grants or an exact duplicate of those grants.
$inherited='(A;ID;FA;;;SY)(A;ID;FA;;;BA)(A;ID;0x1200a9;;;BU)'
$duplicate=$inherited.Replace(';ID;',';;')
$access=$acl.GetSecurityDescriptorSddlForm([Security.AccessControl.AccessControlSections]::Access)
if($acl.GetOwner([Security.Principal.SecurityIdentifier]).Value -ne 'S-1-5-32-544' -or
   $access -cnotin @("D:$inherited","D:AI$inherited","D:AI$duplicate$inherited")){
    throw 'Unexpected helper file permissions.'
}
$scheduler=New-Object -ComObject 'Schedule.Service'
$scheduler.Connect()
$task=$scheduler.GetFolder('\').GetTask('MapleBar-TaskbarTheme')
$actions=$task.Definition.Actions
if($actions.Count -ne 1 -or $actions.Item(1).Path -ne $dest -or $actions.Item(1).Arguments -or $task.State -ne 3){
    throw 'Expected an idle Maple task with a single fixed action.'
}
$bytes=[IO.File]::ReadAllBytes($Helper)
$hash=[Security.Cryptography.SHA256]::Create()
try{
    if([BitConverter]::ToString($hash.ComputeHash($bytes)).Replace('-','') -ne $Sha256){throw 'New helper hash mismatch.'}
}finally{$hash.Dispose()}
if((Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -ne $PreviousSha256){throw 'Installed helper has changed.'}
if($ValidateOnly){'Validated update. No changes made.';return}

$temp=[IO.Path]::Combine($dir,([guid]::NewGuid().ToString()+'.tmp'))
$stream=[IO.File]::Open($temp,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
try{
    try{$stream.Write($bytes,0,$bytes.Length)}finally{$stream.Dispose()}
    if((Get-FileHash -LiteralPath $temp -Algorithm SHA256).Hash -ne $Sha256){throw 'Staged file verification failed.'}
    [IO.File]::Replace($temp,$dest,[System.Management.Automation.Language.NullString]::Value)
}finally{
    if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}
}
