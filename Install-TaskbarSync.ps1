# One-time installer for 64-bit Windows PowerShell. The scheduled action is
# the fixed palette executable only. This script is never run by the task.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Helper,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$Sha256,
    [Parameter(Mandatory)][string]$UserSid,
    [switch]$ValidateOnly
)
$ErrorActionPreference='Stop'
$me=[Security.Principal.WindowsIdentity]::GetCurrent()
if(!$([Environment]::Is64BitProcess) -or $me.User.Value -ne $UserSid){throw 'Use 64-bit PowerShell as the Maple user.'}
if(!$ValidateOnly -and !([Security.Principal.WindowsPrincipal]$me).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){
    throw 'Administrator approval is required for setup.'
}
$dir=[IO.Path]::Combine([Environment]::GetFolderPath('ProgramFiles'),'MapleBarTaskbar')
$dest=[IO.Path]::Combine($dir,'MapleTaskbar.exe')
if([IO.Directory]::Exists($dir) -or [IO.File]::Exists($dir)){throw 'The taskbar helper directory already exists.'}
$bytes=[IO.File]::ReadAllBytes($Helper)
$hash=[Security.Cryptography.SHA256]::Create()
try{
    if([BitConverter]::ToString($hash.ComputeHash($bytes)).Replace('-','') -ne $Sha256){throw 'Helper hash mismatch.'}
}finally{$hash.Dispose()}

$scheduler=New-Object -ComObject 'Schedule.Service'
$scheduler.Connect()
$root=$scheduler.GetFolder('\')
$name='MapleBar-TaskbarTheme'
$definition=$scheduler.NewTask(0)
$definition.RegistrationInfo.Description='Apply the selected Maple Bar palette to the Windhawk Blob taskbar. No automatic triggers.'
$definition.Principal.UserId=$UserSid
$definition.Principal.LogonType=3 # interactive token
$definition.Principal.RunLevel=1 # highest available
$definition.Settings.AllowDemandStart=$true
$definition.Settings.DisallowStartIfOnBatteries=$false
$definition.Settings.StopIfGoingOnBatteries=$false
$definition.Settings.ExecutionTimeLimit='PT30S'
$definition.Settings.MultipleInstances=1 # queue so the newest selection wins
$action=$definition.Actions.Create(0)
$action.Path=$dest
$action.WorkingDirectory=$dir
# The signed-in user can read and run the task. Modification requires elevation.
$sddl="O:BAG:BAD:P(A;;FA;;;SY)(A;;FA;;;BA)(A;;GRGX;;;$UserSid)"
if($ValidateOnly){
    $null=$root.RegisterTaskDefinition($name,$definition,1,$UserSid,$null,3,$sddl)
    'Validated task. No task or files installed.'
    return
}

# Create a fresh protected directory. Never reuse or update a user-provided path.
$security=New-Object Security.AccessControl.DirectorySecurity
$security.SetSecurityDescriptorSddlForm('O:BAG:BAD:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;0x1200a9;;;BU)')
$null=[IO.Directory]::CreateDirectory($dir,$security)
try{
    $stream=[IO.File]::Open($dest,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try{$stream.Write($bytes,0,$bytes.Length)}finally{$stream.Dispose()}
    # CREATE only, with no additional ACE for the principal and no stored password.
    $null=$root.RegisterTaskDefinition($name,$definition,0x12,$UserSid,$null,3,$sddl)
}catch{
    [IO.File]::Delete($dest)
    [IO.Directory]::Delete($dir,$false)
    throw
}
