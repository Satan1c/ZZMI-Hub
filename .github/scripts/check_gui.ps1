param([Parameter(Mandatory)] [string] $Program)
$ErrorActionPreference = 'Stop'

$WindowSeconds = 90
$SteadySeconds = 10
$PollMilliseconds = 500
$Title = 'ZZMI-Hub'

function Assert-Running($App, $Milliseconds) {
  if ($App.WaitForExit($Milliseconds)) {
    throw "$Program ended with exit code $($App.ExitCode)"
  }
}

function Wait-MainWindow($App) {
  $waited = [Diagnostics.Stopwatch]::StartNew()

  while ($App.MainWindowTitle -ne $Title) {
    if ($waited.Elapsed.TotalSeconds -gt $WindowSeconds) {
      throw "$Program has no window '$Title' after $WindowSeconds seconds, but '$($App.MainWindowTitle)'"
    }

    Assert-Running $App $PollMilliseconds
    $App.Refresh()
  }
}

$app = Start-Process -FilePath $Program -PassThru
$null = $app.Handle # Without the handle the exit code is lost.

try {
  Wait-MainWindow $app
  Assert-Running $app ($SteadySeconds * 1000)
  Write-Output "$Program runs and shows its window"
}
finally {
  if (-not $app.HasExited) {
    $app.Kill($true)
    $null = $app.WaitForExit(10000)
  }
}
