#Requires -Version 7.4
<#
.SYNOPSIS
    drive.ps1 on a Windows machine over SSH: builds the desktop sample here, copies it and this folder there, runs
    drive.ps1 in that machine's console session, and pulls the log and the frames back.

.DESCRIPTION
    For a machine with no display (a Linux build box) and a Windows one that has a desktop. Nothing is cloned
    there, so it can't run old code: each run publishes the sample from this checkout (framework-dependent, win-x64,
    so the machine needs the .NET runtime the sample targets, not the SDK) and copies it with tools/real-window into a
    new folder, C:\runs\metered-real-window\<stamp>, which it deletes once the results are back.

    Real windows need a desktop, and SSH runs in session 0, which has none, so drive.ps1 runs from a one-shot
    scheduled task in the signed-in user's console session (autologon), through that machine's pwsh found by its
    full path (a scheduled task can't find the Store pwsh by name). It waits for the run to end, pulls drive.log,
    exit.txt and frames/ (the frames and the sample's stdout.txt) into -Out (artifacts/real-window/<stamp> by
    default, which git ignores), takes away the task, anything still running from the run's folder and the folder,
    and exits with drive.ps1's code: 0 if every check passed, 2 if there is none (a timeout, a failed start).

    It doesn't start or stop the machine. drive.ps1 takes over that machine's cursor and focus, so ask first, as for
    any run.

    PowerShell 7.4 or later, on Linux, macOS or Windows, with ssh and tar on PATH (Windows 10 and later have their
    own tar), and an SSH alias for the machine that signs in without a password. -NoProfile keeps a profile's settings
    out of the run.

.EXAMPLE
    pwsh -NoProfile -File tools/real-window/remote.ps1 -HostAlias <alias>
.EXAMPLE
    pwsh -NoProfile -File tools/real-window/remote.ps1 -HostAlias <alias> -Only 'switch*,radio*' -Configuration Release
#>
param(
    # The SSH alias of the Windows machine; METERED_REAL_WINDOW_HOST by default.
    [string]$HostAlias = $env:METERED_REAL_WINDOW_HOST,
    # The build to publish and run, as drive.ps1 takes it. A Debug build also has the performance line to check.
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    # Passed to drive.ps1: the sections to run, by their titles as -like patterns, comma-separated.
    [string]$Only = '*',
    # Where the results go here.
    [string]$Out = '',
    # How long to wait for drive.ps1 to end.
    [int]$TimeoutMinutes = 30
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
if (-not $HostAlias) { throw 'Name the Windows machine: -HostAlias <ssh alias>, or set METERED_REAL_WINDOW_HOST.' }
function Step([string]$text) { Write-Host "-- $text" }

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..' '..')).Path
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
if (-not $Out) { $Out = Join-Path $repo 'artifacts' 'real-window' $stamp }
$remote = "C:\runs\metered-real-window\$stamp"
$task = "metered-real-window-$stamp"

# Runs a script on the machine in its own PowerShell, sent encoded so that no quoting is lost on the way, and
# returns its output. Throws if it fails. Progress is off: an encoded command sends it back as CLIXML on stderr.
function Remote([string]$script) {
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes("`$ErrorActionPreference = 'Stop'; `$ProgressPreference = 'SilentlyContinue'`n" + $script))
    $output = & ssh -o BatchMode=yes -o ConnectTimeout=15 $HostAlias "powershell -NoProfile -NonInteractive -EncodedCommand $encoded"
    if ($LASTEXITCODE -ne 0) { throw "On ${HostAlias}: the script failed ($LASTEXITCODE): $output" }
    $output
}

Step "Checking $HostAlias"
$pwsh = Remote "(Get-Command pwsh -ErrorAction SilentlyContinue).Source"
if (-not $pwsh) { throw "$HostAlias has no pwsh on its PATH." }
# query user writes to stderr and fails when no one is signed in, which is the answer 0 here.
$session = Remote "`$ErrorActionPreference = 'Continue'; @(query user 2>`$null | Select-String 'console\s+\d+\s+Active').Count"
if ([int]"$session" -lt 1) { throw "No one is signed in at $HostAlias's console, so nothing can drive a window there. Is autologon on?" }

# Stops the run: the task, and anything still running from the run's folder (drive.ps1's pwsh too, which stopping
# the task leaves running, and the sample).
function StopRun {
    Remote @"
Stop-ScheduledTask -TaskName '$task' -ErrorAction SilentlyContinue
Get-CimInstance Win32_Process | Where-Object { `$_.CommandLine -like '*$remote\*' -or `$_.ExecutablePath -like '$remote\*' } |
    ForEach-Object { Stop-Process -Id `$_.ProcessId -Force -ErrorAction SilentlyContinue }
Start-Sleep -Seconds 1
"@ | Out-Null
}

# Takes everything this run put on the machine away again.
function CleanUp {
    StopRun
    $left = Remote @"
Unregister-ScheduledTask -TaskName '$task' -Confirm:`$false -ErrorAction SilentlyContinue
Remove-Item -Recurse -Force '$remote' -ErrorAction SilentlyContinue
Test-Path '$remote'
"@
    if ("$left" -eq 'True') { Write-Warning "$remote is still on $HostAlias; delete it by hand." }
}

$exitCode = $null
$publish = Join-Path ([IO.Path]::GetTempPath()) "metered-real-window-$stamp"
try {
    try {
        Step "Publishing the $Configuration desktop sample for win-x64"
        Push-Location $repo
        try {
            & dotnet publish (Join-Path 'samples' 'Metered.Sample.Desktop') -c $Configuration -r win-x64 --self-contained false -o $publish -nologo -v q
            if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)." }
        } finally {
            Pop-Location
        }

        Step "Copying it and tools/real-window to $HostAlias`:$remote"
        Remote "New-Item -ItemType Directory -Force '$remote\app', '$remote\tools\real-window', '$remote\out' | Out-Null" | Out-Null
        foreach ($copy in @(@{ From = $publish; To = "$remote\app" }, @{ From = $PSScriptRoot; To = "$remote\tools\real-window" })) {
            # PowerShell 7.4 passes bytes between native commands as they are. $LASTEXITCODE is ssh's alone, so
            # what arrived is counted below.
            & tar -C $copy.From -cf - . | & ssh -o BatchMode=yes $HostAlias "tar -xf - -C '$($copy.To)'"
            if ($LASTEXITCODE -ne 0) { throw "Copying $($copy.From) failed ($LASTEXITCODE)." }
            $want = @(Get-ChildItem -Recurse -File $copy.From).Count
            $got = Remote "@(Get-ChildItem -Recurse -File '$($copy.To)').Count"
            if ([int]"$got" -ne $want) { throw "Copying $($copy.From): $got of $want files arrived." }
        }
    } finally {
        Remove-Item -Recurse -Force $publish -ErrorAction SilentlyContinue
    }

    Step "Running drive.ps1 in $HostAlias's console session"
    Remote @"
`$run = @'
& '$pwsh' -NoProfile -File '$remote\tools\real-window\drive.ps1' -Exe '$remote\app\Metered.Sample.Desktop.exe' -Configuration $Configuration -Only '$($Only -replace "'", "''")' -Out '$remote\out\frames' *> '$remote\out\drive.log'
# No code means drive.ps1 never ran: 99, not a pass.
`$code = if (`$null -eq `$LASTEXITCODE) { 99 } else { `$LASTEXITCODE }
`$code | Set-Content '$remote\out\exit.txt'
'@
Set-Content -Path '$remote\run.ps1' -Value `$run
`$action = New-ScheduledTaskAction -Execute '$pwsh' -Argument '-NoProfile -ExecutionPolicy Bypass -File $remote\run.ps1'
`$principal = New-ScheduledTaskPrincipal -UserId `$env:USERNAME -LogonType Interactive -RunLevel Highest
Register-ScheduledTask -TaskName '$task' -Action `$action -Principal `$principal -Force | Out-Null
Start-ScheduledTask -TaskName '$task'
"@ | Out-Null

    $deadline = (Get-Date).AddMinutes($TimeoutMinutes)
    $state = ''
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 10
        $state = Remote "if (Test-Path '$remote\out\exit.txt') { 'done' } else { (Get-ScheduledTask -TaskName '$task').State.ToString() }"
        if ($state -ne 'Running' -and $state -ne 'Queued') { break }
    }
    if ($state -eq 'Running' -or $state -eq 'Queued') {
        Write-Warning "drive.ps1 didn't end within $TimeoutMinutes minutes; stopping it."
        StopRun
    } elseif ($state -ne 'done') {
        $result = Remote "(Get-ScheduledTaskInfo -TaskName '$task').LastTaskResult"
        Write-Warning "The task ended without drive.ps1's exit code (task result $result)."
    }

    # On a timeout too, for the log and frames so far.
    Step "Pulling the results back to $Out"
    New-Item -ItemType Directory -Force $Out | Out-Null
    & ssh -o BatchMode=yes $HostAlias "tar -cf - -C '$remote\out' ." | & tar -xf - -C $Out
    if ($LASTEXITCODE -ne 0) { Write-Warning "Pulling the results failed ($LASTEXITCODE)." }
    $exitFile = Join-Path $Out 'exit.txt'
    $code = 0
    if ($state -eq 'done' -and (Test-Path $exitFile) -and [int]::TryParse((Get-Content $exitFile -Raw).Trim(), [ref]$code)) { $exitCode = $code }
    $log = Join-Path $Out 'drive.log'
    if (Test-Path $log) { Get-Content $log | Select-Object -Last 3 | ForEach-Object { Write-Host $_ } }
} finally {
    CleanUp
}

if ($null -eq $exitCode) { Write-Host "No exit code from drive.ps1: see $Out"; exit 2 }
Write-Host "drive.ps1 exited $exitCode; results in $Out"
exit $exitCode
