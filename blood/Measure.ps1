#Requires -Version 7.2
[CmdletBinding()]
param(
    [ValidateRange(3,50)][int]$Blocks = 5,
    [switch]$SkipBuild
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$boot = Join-Path $env:LOCALAPPDATA 'Programs\Blood\env.ps1'
if (Test-Path -LiteralPath $boot) { & $boot }
$compiler = (Get-Command blood.exe).Source
$reference = Join-Path $root 'bin\BloodTools\BloodReference.exe'
$native = Join-Path $root 'bin\Blood\MapleBar.exe'
$fixture = Join-Path $PSScriptRoot 'fixtures\sample-options.json'
$out = Join-Path $root 'bin\BloodMetrics'
[void][IO.Directory]::CreateDirectory($out)
$rows = [Collections.Generic.List[object]]::new()

function Invoke-Measurement([string]$File, [string[]]$Arguments) {
    $start = [Diagnostics.ProcessStartInfo]::new($File)
    $start.WorkingDirectory = $PSScriptRoot
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    foreach ($item in $Arguments) { $start.ArgumentList.Add($item) }
    $start.Environment['BLOOD_JOBS'] = '1'
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $proc = [Diagnostics.Process]::Start($start)
    try {
        $text = $proc.StandardOutput.ReadToEndAsync()
        $errors = $proc.StandardError.ReadToEndAsync()
        $proc.WaitForExit()
        $watch.Stop()
        if ($proc.ExitCode -ne 0) { throw "$File failed with $($proc.ExitCode) $($errors.Result) $($text.Result)" }
        return [pscustomobject]@{ WallMs=$watch.Elapsed.TotalMilliseconds; Output=$text.Result.Trim() }
    } finally { $proc.Dispose() }
}

function Get-Quantile([double[]]$Samples, [double]$Probability) {
    $sorted = @($Samples | Sort-Object)
    $index = $Probability * ($sorted.Count - 1)
    $i = [int][Math]::Floor($index)
    $j = [int][Math]::Ceiling($index)
    return ($sorted[$i] + ($sorted[$j] - $sorted[$i]) * ($index - $i))
}

Push-Location -LiteralPath $PSScriptRoot
try {
    if (!$SkipBuild) {
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $native))
        dotnet build ..\packaging\BloodReference.csproj -c Release --artifacts-path ..\obj\BloodTools -o ..\bin\BloodTools -m:1 -p:UseSharedCompilation=false -v:q --nologo
        if ($LASTEXITCODE) { throw 'Reference build failed' }
        $built = Invoke-Measurement $compiler @('build','maple.main','-o',$native)
        Write-Host ('Release build this run {0:N1} ms' -f $built.WallMs)
    }
    foreach ($tool in @('check','test','build')) {
        $cmd = if ($tool -eq 'build') { @('build','maple.main','-o',$native) } else { @($tool) }
        $null = Invoke-Measurement $compiler $cmd
        for ($i=0; $i -lt 2*$Blocks; $i++) {
            $run = Invoke-Measurement $compiler $cmd
            $rows.Add([pscustomobject]@{Task="warm $tool"; Engine='Blood'; Milliseconds=$run.WallMs; Count=1; Checksum=''; ProcessMs=$run.WallMs})
        }
    }
    # The compiled programs time only in-memory user work after three warmup
    # batches. The parent also records total wall time including process startup.
    foreach ($task in @('resize','preferences')) {
        $n = if ($task -eq 'resize') { 8000000 } else { 14000 }
        $checksum = $null
        for ($block=0; $block -lt $Blocks; $block++) {
            foreach ($engine in @('Blood','C#','C#','Blood')) {
                $file = if ($engine -eq 'Blood') { $native } else { $reference }
                $run = Invoke-Measurement $file @('--measure',$task,$fixture,"$n")
                if ($run.Output -notmatch '^([1-9][0-9]*) ([1-9][0-9]*)$') { throw "Bad measurement $($run.Output)" }
                if ($null -eq $checksum) { $checksum = $Matches[1] }
                if ($checksum -ne $Matches[1]) { throw "Output mismatch in $task ($engine)" }
                $rows.Add([pscustomobject]@{Task=$task; Engine=$engine; Milliseconds=([double]$Matches[2] / 1e6); Count=$n; Checksum=$checksum; ProcessMs=$run.WallMs})
            }
        }
    }
    $rows | Export-Csv -NoTypeInformation -LiteralPath "$out\samples.csv"
    $report = foreach ($g in ($rows | Group-Object Task,Engine)) {
        $p50 = Get-Quantile $g.Group.Milliseconds 0.5
        $p95 = Get-Quantile $g.Group.Milliseconds 0.95
        $row = $g.Group[0]
        [pscustomobject]@{
            Task=$row.Task; Engine=$row.Engine; Samples=$g.Count; Batch=$row.Count
            MedianMs=[Math]::Round($p50,4); P95Ms=[Math]::Round($p95,4)
            MedianNsPerOp=[Math]::Round($p50 * 1e6 / $row.Count,2); Checksum=$row.Checksum
        }
    }
    $report | ConvertTo-Json | Set-Content -LiteralPath "$out\report.json"
    $report | Format-Table -AutoSize
} finally { Pop-Location }
