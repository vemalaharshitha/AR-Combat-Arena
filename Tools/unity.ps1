# Runs one Unity batch step for this project. Close the project in the Unity Editor first.
# Usage: powershell -ExecutionPolicy Bypass -File Tools\unity.ps1 -Step EditMode
# -Filter runs only tests whose name matches, for quick checks. Run everything before a build.
param([Parameter(Mandatory)][ValidateSet('Foundation','Preview','EditMode','PlayMode','Windows','iOS','Android')][string]$Step, [string]$Filter)
$root = Split-Path $PSScriptRoot -Parent
$version = ((Get-Content "$root\ProjectSettings\ProjectVersion.txt")[0] -split ': ')[1]
$editor = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (-not (Test-Path $editor)) { throw "Unity $version is not installed at $editor" }
New-Item -ItemType Directory -Force "$root\Logs","$root\TestResults" | Out-Null
$log = "$root\Logs\$Step.log"; $xml = "$root\TestResults\$Step.xml"
Remove-Item $xml -ErrorAction SilentlyContinue
$target = if ($Step -in 'iOS','Android') { $Step } else { 'Win64' }
$action = switch ($Step) {
  'Foundation' { '-quit -executeMethod ARCombatArena.EditorTools.FoundationBuilder.Run' }
  'Preview'    { '-quit -executeMethod ARCombatArena.EditorTools.StageBuilder.Preview' }
  'Windows'    { '-quit -executeMethod ARCombatArena.EditorTools.BuildTool.Windows' }
  'iOS'        { '-quit -executeMethod ARCombatArena.EditorTools.BuildTool.ExportIOS' }
  'Android'    { '-quit -executeMethod ARCombatArena.EditorTools.BuildTool.Android' }
  default      { "-runTests -testPlatform $Step -testResults `"$xml`"" + $(if ($Filter) { " -testFilter `"$Filter`"" }) }
}
if ($Step -eq 'Android') {
  # Gradle cannot open its local socket under AppData when this runs inside the Claude desktop app.
  $env:TEMP = $env:TMP = "$root\Logs\Tmp"; New-Item -ItemType Directory -Force $env:TEMP | Out-Null
}
$watch = [Diagnostics.Stopwatch]::StartNew()
$p = Start-Process $editor -PassThru -WindowStyle Hidden -ArgumentList "-batchmode -projectPath `"$root`" -buildTarget $target -logFile `"$log`" $action"
$null = $p.Handle  # keeps the exit code readable
$p.WaitForExit()
"$Step exit $($p.ExitCode) in $([int]$watch.Elapsed.TotalSeconds)s"
Select-String $log -Pattern 'error CS\d|warning CS\d|Shader error|\[Foundation\]|\[Build\]|Exception:|another Unity instance' | ForEach-Object Line | Select-Object -Unique -First 25
if (Test-Path $xml) {
  $run = ([xml](Get-Content -Raw $xml)).'test-run'
  "Tests: $($run.total) total, $($run.passed) passed, $($run.failed) failed, $($run.skipped) skipped"
  foreach ($t in $run.SelectNodes("//test-case[@result='Failed']")) { "FAILED $($t.fullname): $($t.failure.message.InnerText)" }
}
exit $p.ExitCode
