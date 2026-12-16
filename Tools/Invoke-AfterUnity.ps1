#requires -Version 7
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9._-]{0,79}$')][string]$TaskId,
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9._-]{0,79}$')][string]$RunId,
    [Parameter(Mandatory)][string]$EvidenceRoot,
    [Parameter(Mandatory)][string]$EditorPath,
    [string]$ProjectPath = (Join-Path $PSScriptRoot '../X-Idle'),
    [ValidateSet('EditMode', 'PlayMode')][string]$Mode = 'EditMode',
    [string]$TestFilter,
    [ValidateRange(1, 14400)][int]$TimeoutSeconds = 2400,
    [ValidatePattern('^[a-zA-Z0-9._:-]+$')][string]$ScreenshotDevice
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$started = [DateTimeOffset]::UtcNow
[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($EvidenceRoot)) | Out-Null
$run = New-Item -ItemType Directory -Path (Join-Path $EvidenceRoot $RunId)
$editorLog = Join-Path $run.FullName 'editor.log'
$testReport = Join-Path $run.FullName 'tests.xml'
$cliLog = Join-Path $run.FullName 'unity-cli.json'
$stderrLog = Join-Path $run.FullName 'unity-cli.stderr.log'
$invocationPath = Join-Path $run.FullName 'invocation.json'
$resultPath = Join-Path $run.FullName 'result.json'
$screenshotPath = Join-Path $run.FullName 'device.png'

$result = [ordered]@{
    taskId = $TaskId
    runId = $RunId
    startUtc = $started.ToString('o')
    timeoutSeconds = $TimeoutSeconds
    projectPath = $null
    commit = $null
    gitStatusAtStart = $null
    runnerSha256 = (Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash
    pinnedEditor = $null
    installedEditor = $null
    mode = $Mode
    testFilter = $TestFilter
    status = 'failed'
    exitCode = 1
    unityCliExitCode = $null
    tests = $null
    screenshot = [ordered]@{ status = 'skipped'; reason = 'No screenshot device was selected.' }
    error = $null
    evidence = [ordered]@{}
}

$lock = $null
try {
    $project = (Resolve-Path -LiteralPath $ProjectPath).ProviderPath
    $result.projectPath = $project
    $result.commit = git -C $project rev-parse --verify HEAD
    if ($LASTEXITCODE -ne 0) { throw 'Could not identify the project Git commit.' }
    $pinLine = Get-Content -LiteralPath (Join-Path $project 'ProjectSettings/ProjectVersion.txt') |
        Where-Object { $_ -match '^m_EditorVersionWithRevision:' }
    if ($pinLine -notmatch '^m_EditorVersionWithRevision:\s+(\S+)\s+\(([a-f0-9]+)\)$') {
        throw 'The Unity version and revision are missing from ProjectVersion.txt.'
    }
    $version = $Matches[1]
    $result.pinnedEditor = '{0}_{1}' -f $version, $Matches[2]
    $editor = Get-Item -LiteralPath $EditorPath
    $result.installedEditor = $editor.VersionInfo.ProductVersion
    if ($result.installedEditor -ne $result.pinnedEditor) {
        throw "Expected Unity $($result.pinnedEditor), found $($result.installedEditor) at $EditorPath."
    }

    $logs = Join-Path $project 'Logs'
    [IO.Directory]::CreateDirectory($logs) | Out-Null
    try {
        $lock = [IO.File]::Open((Join-Path $logs 'AfterSupervisedRunner.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
    } catch [IO.IOException] {
        $result.status = 'locked'
        throw 'The project lock is unavailable. Check for another supervised run and retry when it exits.'
    }

    $result.gitStatusAtStart = @(git -C $project status --porcelain=v1 --untracked-files=normal)
    if ($LASTEXITCODE -ne 0) { throw 'Could not read the project Git status.' }

    $unityCli = (Get-Command unity -CommandType Application).Source
    $testArgs = @(
        'test', $project, '--non-interactive', '--format', 'json', '--mode', $Mode,
        '--editor-path', $editor.FullName, '--editor-version', $version,
        '--timeout', $TimeoutSeconds, '--output', $testReport
    )
    if ($TestFilter) { $testArgs += @('--filter', $TestFilter) }
    $testArgs += @('--', '-nographics', '-logFile', $editorLog)
    $result.evidence['invocation.json'] = $invocationPath
    [IO.File]::WriteAllText($invocationPath, (@{ executable = $unityCli; arguments = $testArgs; run = $result } | ConvertTo-Json -Depth 7))

    Push-Location -LiteralPath $run.FullName
    try {
        & $unityCli @testArgs 1> $cliLog 2> $stderrLog
        $result.unityCliExitCode = $LASTEXITCODE
    } finally {
        Pop-Location
    }
    if ($result.unityCliExitCode -eq 14) {
        $result.exitCode = 14
        $result.status = 'timed-out'
        throw "Unity exceeded the $TimeoutSeconds-second timeout."
    }
    if (Test-Path -LiteralPath $testReport) {
        [xml]$report = Get-Content -Raw -LiteralPath $testReport
        $suite = $report.'test-run'
        if (-not $suite -or $suite.total -notmatch '^\d+$') {
            throw 'Unity wrote an invalid NUnit test report.'
        }
        $result.tests = [ordered]@{
            total = [int]$suite.total
            passed = [int]$suite.passed
            failed = [int]$suite.failed
            skipped = [int]$suite.skipped
            result = $suite.result
        }
    }
    if ($result.unityCliExitCode -ne 0) {
        $result.exitCode = $result.unityCliExitCode
        throw "Unity CLI exited with code $($result.unityCliExitCode). See the run logs."
    }
    if (-not $result.tests -or $result.tests.passed -eq 0 -or $result.tests.result -ne 'Passed') {
        throw 'Unity did not report a passing run with at least one executed test.'
    }
    if (-not (Test-Path -LiteralPath $editorLog -PathType Leaf)) {
        throw 'Unity did not write the requested editor log.'
    }
    $result.status = 'passed'
    $result.exitCode = 0
} catch {
    $result.error = $_.Exception.Message
} finally {
    if ($lock) { $lock.Dispose() }
}

if ($ScreenshotDevice) {
    $result.screenshot = [ordered]@{ status = 'failed'; device = $ScreenshotDevice; reason = $null }
    $capture = $null
    $png = $null
    try {
        $adb = Join-Path (Split-Path -Parent $EditorPath) 'Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
        $capture = New-Object System.Diagnostics.Process
        $capture.StartInfo.FileName = $adb
        $capture.StartInfo.Arguments = "-s $ScreenshotDevice exec-out screencap -p"
        $capture.StartInfo.UseShellExecute = $false
        $capture.StartInfo.CreateNoWindow = $true
        $capture.StartInfo.RedirectStandardOutput = $true
        $capture.StartInfo.RedirectStandardError = $true
        $png = New-Object IO.MemoryStream
        [void]$capture.Start()
        $copy = $capture.StandardOutput.BaseStream.CopyToAsync($png)
        $adbError = $capture.StandardError.ReadToEndAsync()
        if (-not $capture.WaitForExit(15000)) {
            $capture.Kill()
            throw 'Android screenshot capture exceeded 15 seconds.'
        }
        [void]$copy.GetAwaiter().GetResult()
        if ($capture.ExitCode -ne 0) { throw "adb capture failed. $($adbError.GetAwaiter().GetResult().Trim())" }
        $bytes = $png.ToArray()
        if ($bytes.Length -lt 8 -or [BitConverter]::ToString($bytes, 0, 8) -ne '89-50-4E-47-0D-0A-1A-0A') {
            throw 'adb did not return a PNG.'
        }
        [IO.File]::WriteAllBytes($screenshotPath, $bytes)
        $result.screenshot.status = 'captured'
    } catch {
        $result.screenshot.reason = $_.Exception.Message
    } finally {
        if ($capture) { $capture.Dispose() }
        if ($png) { $png.Dispose() }
    }
}

foreach ($item in @($editorLog, $testReport, $cliLog, $stderrLog, $screenshotPath)) {
    if (Test-Path -LiteralPath $item -PathType Leaf) {
        $result.evidence[[IO.Path]::GetFileName($item)] = $item
    }
}
$result.evidence['result.json'] = $resultPath
$finished = [DateTimeOffset]::UtcNow
$result.finishUtc = $finished.ToString('o')
$result.durationSeconds = [math]::Round(($finished - $started).TotalSeconds, 1)
$json = $result | ConvertTo-Json -Depth 6
[IO.File]::WriteAllText($resultPath, $json)
Write-Output $json
exit $result.exitCode