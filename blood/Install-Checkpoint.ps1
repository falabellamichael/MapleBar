#Requires -Version 7.2
[CmdletBinding()]
param([switch]$Inspect, [switch]$Rebuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'bin\BloodDesktop'
$target = Join-Path $env:LOCALAPPDATA 'Programs\MapleBar'
$state = Join-Path $env:LOCALAPPDATA 'MapleBar'
$app = Join-Path $target 'MapleBar.exe'
$prefs = Join-Path $state 'preferences.json'
$reference = Join-Path $root 'bin\BloodTools\BloodReference.exe'
if ($Rebuild -and !$Inspect) { & (Join-Path $PSScriptRoot 'Build.ps1') }

# Inspect and close only the installed app. Never broadcast an exit signal.
if (!('MapleCheckpoint' -as [type])) {
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
public static class MapleCheckpoint {
    public struct Box {
        public int L,T,R,B;
        public int Width => R-L;
        public int Height => B-T;
        public override string ToString() => L+","+T+","+R+","+B;
    }
    public class Surface { public long Handle; public string Name,Class; public Box Rect; public uint Dpi; }
    delegate bool Visit(IntPtr h,IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit fn,IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h,Visit fn,IntPtr p);
    [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h,int index);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeoutW(IntPtr h,int msg,IntPtr w,IntPtr l,uint flags,uint timeout,out UIntPtr value);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Box rect);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder text,int n);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder text,int n);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern bool SystemParametersInfoW(int a,int n,out Box box,int flags);
    [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h,int msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h,string key);
    public static long State(long h,string key) => GetProp((IntPtr)h,"MapleBar."+key).ToInt64();
    public static Box Work() {
        var prior=SetThreadDpiAwarenessContext((IntPtr)(-4));
        try {
            Box r;
            if (!SystemParametersInfoW(0x30,0,out r,0)) throw new Exception("Cannot read work area.");
            return r;
        } finally { SetThreadDpiAwarenessContext(prior); }
    }
    public static List<Surface> Surfaces(int pid) {
        var prior=SetThreadDpiAwarenessContext((IntPtr)(-4));
        try {
            var result=new List<Surface>();
            EnumWindows((h,p)=>{
                int owner;
                GetWindowThreadProcessId(h,out owner);
                if(owner!=pid || !IsWindowVisible(h)) return true;
                var title=new StringBuilder(96);
                var cls=new StringBuilder(128);
                GetWindowText(h,title,96); GetClassName(h,cls,128);
                var name=title.ToString();
                if(name!="Maple Bar" && name!="Maple sidebar" && name!="Maple Sidebar" &&
                    name!="Maple AI" && name!="Calendar") name="Other";
                Box box;
                if (GetWindowRect(h,out box))
                    result.Add(new Surface {Handle=(long)h,Name=name,Class=cls.ToString(),Rect=box,Dpi=GetDpiForWindow(h)});
                return true;
            },IntPtr.Zero);
            return result;
        } finally { SetThreadDpiAwarenessContext(prior); }
    }
    // GDI panels expose the native EDIT as a UIA pane. Inspect only the
    // size and style of the visible composer. Never read a chat or password.
    public static bool EmptyComposer(int pid,Surface panel) {
        int count=0;
        bool ready=true;
        var prior=SetThreadDpiAwarenessContext((IntPtr)(-4));
        try {
            EnumChildWindows((IntPtr)panel.Handle,(h,p)=>{
                if(!IsWindowVisible(h))return true;
                var cls=new StringBuilder(80);
                GetClassName(h,cls,80);
                if(!cls.ToString().Equals("Edit",StringComparison.OrdinalIgnoreCase))return true;
                count++;
                GetWindowThreadProcessId(h,out int owner);
                int style=GetWindowLongW(h,-16);
                if(owner!=pid || (style & (0x20|0x800|0x08000000))!=0 || (style & 4)==0 ||
                   !GetWindowRect(h,out Box rect) || Math.Abs(rect.B-panel.Rect.B+65*panel.Dpi/96.0)>2 ||
                   SendMessageTimeoutW(h,14,IntPtr.Zero,IntPtr.Zero,2,500,out UIntPtr length)==IntPtr.Zero ||
                   length.ToUInt64()!=0) ready=false;
                return true;
            },IntPtr.Zero);
            return ready && count==1;
        } finally { SetThreadDpiAwarenessContext(prior); }
    }
    public static bool Close(int pid,long handle) {
        int owner;
        var h=(IntPtr)handle;
        GetWindowThreadProcessId(h,out owner);
        var title=new StringBuilder(96);
        GetWindowText(h,title,96);
        return pid==owner && title.ToString()=="Maple Bar" && PostMessageW(h,0x10,IntPtr.Zero,IntPtr.Zero);
    }
}
'@
}

function Get-InstalledMaple {
    $session = [Diagnostics.Process]::GetCurrentProcess().SessionId
    $found = @(Get-Process -Name MapleBar -ErrorAction SilentlyContinue | Where-Object { $_.SessionId -eq $session -and $_.Path -eq $app })
    if ($found.Count -gt 1) { throw 'Multiple installed processes found. No process was stopped.' }
    if ($found.Count -eq 1) { return $found[0] }
}

function Test-MapleReady($Process, $Windows) {
    if (!$Process) { return $true }
    if (!$Process.Responding -or @($Windows | Where-Object Name -eq 'Other').Count) { return $false }
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $properties = [Windows.Automation.AutomationElement]
    $control = [Windows.Automation.ControlType]
    foreach ($view in $Windows) {
        if ($view.Name -eq 'Maple Bar' -and [MapleCheckpoint]::State($view.Handle,'UpdateState') -eq 2) { return $false }
        if ($view.Name -ne 'Maple AI') { continue }
        if ($view.Class -eq 'MapleBar.Blood.Desktop') {
            if (![MapleCheckpoint]::EmptyComposer($Process.Id,$view)) { return $false }
            continue
        }
        $surface = $properties::FromHandle([IntPtr]$view.Handle)
        if (!$surface) { return $false }
        $edits = [Windows.Automation.PropertyCondition]::new($properties::ControlTypeProperty,$control::Edit)
        $buttons = [Windows.Automation.PropertyCondition]::new($properties::ControlTypeProperty,$control::Button)
        foreach ($button in $surface.FindAll([Windows.Automation.TreeScope]::Descendants,$buttons)) {
            if ($button.Current.Name -match '^(Stop|Cancel|Decline|Approve|Save|Send result)') { return $false }
        }
        $n = 0
        foreach ($field in $surface.FindAll([Windows.Automation.TreeScope]::Descendants,$edits)) {
            if ($field.Current.IsOffscreen) { continue }
            if ($field.Current.IsPassword) { return $false }
            $value = $null
            if (!$field.TryGetCurrentPattern([Windows.Automation.ValuePattern]::Pattern,[ref]$value)) { return $false }
            if (!$value.Current.IsReadOnly) {
                if ($value.Current.Value.Length -ne 0) { return $false }
                $n++
            }
        }
        if ($n -ne 1) { return $false }
    }
    return $true
}

function Stop-InstalledMaple($Process) {
    if (!$Process -or $Process.HasExited) { return }
    $surfaces = [MapleCheckpoint]::Surfaces($Process.Id)
    $bar = @($surfaces | Where-Object Name -eq 'Maple Bar')
    if ($bar.Count -ne 1 -or !(Test-MapleReady $Process $surfaces)) {
        throw 'Finish the current draft, action or dialog before updating. Maple was left running.'
    }
    if (![MapleCheckpoint]::Close($Process.Id,$bar[0].Handle) -or !$Process.WaitForExit(20000)) {
        throw 'Maple did not close normally. No forced shutdown was attempted.'
    }
}

function Assert-MaplePath([string]$Path) {
    if ((Test-Path -LiteralPath $Path) -and ((Get-Item -LiteralPath $Path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Refusing a linked deployment path $Path"
    }
}

function Copy-MapleFile([string]$From,[string]$To) {
    Assert-MaplePath $To
    $dir = [IO.Path]::GetDirectoryName($To)
    [void][IO.Directory]::CreateDirectory($dir)
    $pending = Join-Path $dir ('MapleStage-' + [Guid]::NewGuid().ToString('N') + '.tmp')
    try {
        [IO.File]::Copy($From,$pending,$false)
        if ((Get-FileHash -LiteralPath $pending).Hash -ne (Get-FileHash -LiteralPath $From).Hash) { throw 'Staged bytes changed.' }
        [IO.File]::Move($pending,$To,$true)
    } finally { if (Test-Path -LiteralPath $pending) { Remove-Item -LiteralPath $pending -Force } }
}

function Start-InstalledMaple {
    # The interactive desktop GUI is the requested end state.
    Start-Process -FilePath $app -WorkingDirectory $target -PassThru
}

# After a display change, the previous top window can retain its old DPI
# while the sidebar already has the new scale. Accept only the exact change
# in top thickness when both new windows agree on the sidebar's scale.
function Get-MapleExpectedWork([string]$Before,$PriorTop,$PriorSide,$Top,$Side) {
    if (!$Before -or !$PriorTop -or !$PriorSide -or !$Top -or !$Side -or
        $PriorTop.Dpi -eq $PriorSide.Dpi -or $PriorSide.Dpi -ne $Side.Dpi -or
        $Top.Dpi -ne $Side.Dpi -or $Top.Rect.T -ne $PriorTop.Rect.T -or
        $Top.Rect.Width -ne $PriorTop.Rect.Width -or
        $PriorTop.Rect.Height -ne [math]::Round(24*$PriorTop.Dpi/96) -or
        $Top.Rect.Height -ne [math]::Round(24*$Top.Dpi/96)) { return $Before }
    $edges = $Before.Split(',')
    if ($edges.Count -ne 4 -or [int]$edges[1] -ne $PriorTop.Rect.B) { return $Before }
    $edges[1] = [string]$Top.Rect.B
    return $edges -join ','
}

function Wait-MapleDesktop($Process,$Options,[string]$ExpectedWork,$PriorWindows) {
    $priorTop = $PriorWindows | Where-Object Name -eq 'Maple Bar'
    $priorSide = $PriorWindows | Where-Object Name -eq 'Maple Sidebar'
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $stable = 0
    while ($timer.Elapsed.TotalSeconds -lt 22) {
        Start-Sleep -Milliseconds 300
        $Process.Refresh()
        if ($Process.HasExited) { throw "Maple exited with $($Process.ExitCode)." }
        $windows = [MapleCheckpoint]::Surfaces($Process.Id)
        $top = $windows | Where-Object Name -eq 'Maple Bar'
        $side = $windows | Where-Object Name -eq 'Maple Sidebar'
        $panel = $windows | Where-Object Name -eq 'Maple AI'
        $work = [MapleCheckpoint]::Work()
        $ok = $Process.Responding -and $top.Class -eq 'MapleBar.Blood.Desktop' -and $top.Rect.Width -gt 400 -and
            $top.Rect.Height -eq [math]::Round(24*$top.Dpi/96) -and $work.T -ge $top.Rect.B
        if ($Options.Sidebar) {
            $ok = $ok -and $side.Rect.Width -eq [math]::Round(24*$side.Dpi/96) -and $side.Rect.T -eq $top.Rect.B
            $edge = if ($Options.SidebarRight) { $side.Rect.L } else { $side.Rect.R }
            if ($Options.Pinned) {
                $ok = $ok -and $panel.Rect.T -eq $side.Rect.T -and $panel.Rect.B -eq $side.Rect.B -and
                    $panel.Rect.Width -eq [math]::Round($Options.SidePanelWidth*$side.Dpi/96)
                if ($Options.SidebarRight) { $ok = $ok -and $panel.Rect.R -eq $edge; $edge = $panel.Rect.L }
                else { $ok = $ok -and $panel.Rect.L -eq $edge; $edge = $panel.Rect.R }
            }
            if ($Options.SidebarRight) { $ok = $ok -and $work.R -le $edge }
            else { $ok = $ok -and $work.L -ge $edge }
        }
        if ($ExpectedWork) {
            $expectedArea = Get-MapleExpectedWork $ExpectedWork $priorTop $priorSide $top $side
            $ok = $ok -and "$work" -eq $expectedArea
        }
        if ($ok) { $stable++ } else { $stable = 0 }
        if ($stable -ge 8) {
            if (@($Process.Modules | Where-Object { $_.ModuleName -in 'coreclr.dll','clr.dll' }).Count) { throw 'Unexpected managed runtime.' }
            return
        }
    }
    $windows | Format-Table Name,Class,Rect,Dpi | Out-Host
    throw "Desktop did not settle. Expected work area $ExpectedWork, observed $work."
}

$prior = Get-InstalledMaple
$before = [MapleCheckpoint]::Work().ToString()
$windows = if ($prior) { [MapleCheckpoint]::Surfaces($prior.Id) } else { @() }
if ($Inspect) {
    "Maple PID $($prior.Id), work area $before, safe to update $(Test-MapleReady $prior $windows)"
    $windows | Format-Table Name,Class,Rect,Dpi
    foreach ($bar in $windows | Where-Object Name -eq 'Maple Bar') {
        $chat = [MapleCheckpoint]::State($bar.Handle,'ChatState')
        if ($chat -eq 2) { "In-memory conversation present. Restarting clears it." }
        elseif ($chat -eq 1) { "No in-memory conversations." }
        else { "Conversation state unavailable. Restarting may clear chat history." }
        $code = [MapleCheckpoint]::State($bar.Handle,'DiscordState')
        if ($code -in 1..5) { "Discord replies " + @('','off','connecting','online','replying','need attention')[$code] }
    }
    return
}
if (!(Test-Path -LiteralPath $app -PathType Leaf)) { throw 'This updater requires the existing per-user MapleBar installation.' }
foreach ($dir in $target,$state,$source,(Join-Path $target 'DockRepair'),(Join-Path $source 'DockRepair'),(Join-Path $target 'Art'),(Join-Path $source 'Art'),(Join-Path $state 'Backups')) { Assert-MaplePath $dir }
$files = @('MapleMono-Regular.ttf','MapleMono-Bold.ttf','MapleMono-LICENSE.txt','MapleDiscord.mjs','MapleWeb.mjs','MapleGpu.exe')
foreach ($theme in 0..10) { foreach ($extension in 'atlas','json','toml') { $files += "Art\$theme.$extension" } }
foreach ($name in 'Repair Maple Dock.cmd','Repair-MapleDock.ps1','RustyFiles-Maple-appearance.patch','RustyFiles-LICENSE.txt','README.txt') {
    $files += "DockRepair\$name"
}
$files += 'MapleBar.exe'
$verified = Get-Content -LiteralPath (Join-Path $source 'verified.json') -Raw | ConvertFrom-Json -AsHashtable
if ($verified.Count -ne $files.Count) { throw 'Missing or stale build manifest.' }
foreach ($name in $files) {
    Assert-MaplePath (Join-Path $target $name)
    $path = Join-Path $source $name
    Assert-MaplePath $path
    if ((Get-FileHash -LiteralPath $path).Hash -ne $verified[$name]) { throw "Unverified build file $name" }
}
& $reference --preview (Join-Path $source 'MapleBar.exe')
if ($LASTEXITCODE -ne 0) { throw 'Desktop payload failed its launch test.' }
if ($prior -and !(Test-MapleReady $prior ([MapleCheckpoint]::Surfaces($prior.Id)))) { throw 'Maple has active work. Nothing changed.' }
$backup = Join-Path $state ('Backups\Blood-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
[void][IO.Directory]::CreateDirectory($backup)
$changed = @()
$absent = @()
foreach ($name in $files) {
    $live = Join-Path $target $name
    if (Test-Path -LiteralPath $live) {
        if ((Get-FileHash -LiteralPath $live).Hash -eq $verified[$name]) { continue }
        Copy-MapleFile $live (Join-Path $backup $name)
    } else { $absent += $name }
    $changed += $name
}
if (Test-Path -LiteralPath $prefs) { Copy-MapleFile $prefs (Join-Path $backup 'preferences.json') }
$settings = Get-Content -LiteralPath $prefs -Raw | ConvertFrom-Json
$log = [ordered]@{Before=$before;Changed=$changed;Absent=$absent;Installed=$verified}
$log | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $backup 'checkpoint.json') -Encoding utf8NoBOM
"Checkpoint backup $backup"
if (!$changed.Count -and $prior) { Write-Host 'Already running these bytes.'; return }
if ($prior) {
    if ($prior.HasExited -or (Get-InstalledMaple).Id -ne $prior.Id) { throw 'The installed process changed. Run the check again.' }
    Stop-InstalledMaple $prior
}
$applied = @()
$newProcess = $null
try {
    if (Get-InstalledMaple) { throw 'Another instance started.' }
    foreach ($name in $changed) {
        $live = Join-Path $target $name
        Copy-MapleFile (Join-Path $source $name) $live
        $applied += $name
    }
    foreach ($name in $files) {
        if ((Get-FileHash -LiteralPath (Join-Path $target $name)).Hash -ne $verified[$name]) { throw "Installed bytes differ for $name" }
    }
    $newProcess = Start-InstalledMaple
    $expected = if ($prior -and (!$settings.Pinned -or ($windows | Where-Object Name -eq 'Maple AI'))) { $before } else { '' }
    Wait-MapleDesktop $newProcess $settings $expected $windows
    "Installed and verified $($files.Count) files. Native MapleBar PID $($newProcess.Id), work area $([MapleCheckpoint]::Work())."
    [MapleCheckpoint]::Surfaces($newProcess.Id) | Format-Table Name,Class,Rect,Dpi
} catch {
    $issue = $_
    if ($newProcess -and !$newProcess.HasExited) { Stop-InstalledMaple $newProcess }
    if (Get-InstalledMaple) { throw "Another instance is running. Recovery is in $backup." }
    foreach ($name in $applied) {
        $live = Join-Path $target $name
        if ($name -in $absent) {
            if ((Get-FileHash -LiteralPath $live).Hash -eq $verified[$name]) { Remove-Item -LiteralPath $live -Force }
        } else { Copy-MapleFile (Join-Path $backup $name) $live }
    }
    if ($prior) { $null = Start-InstalledMaple }
    throw "Rolled back to the previous program. $issue"
}
