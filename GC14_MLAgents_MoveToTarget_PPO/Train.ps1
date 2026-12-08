param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("A", "B")]
    [string]$Experiment
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $projectRoot

if (-not (Test-Path ".venv\Scripts\mlagents-learn.exe")) {
    throw "Training environment not found. Follow README.md to create .venv and install requirements-training.txt."
}

if ($Experiment -eq "A") {
    $config = "config/ppo_baseline.yaml"
    $runId = "GC14_MoveToTarget_A_baseline_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
} else {
    $config = "config/ppo_decision_period_10.yaml"
    $runId = "GC14_MoveToTarget_B_DP10_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
    Write-Host "Set the Agent's Decision Requester Decision Period to 10 in the active Unity scene before starting B." -ForegroundColor Yellow
}

& ".venv\Scripts\mlagents-learn.exe" $config --run-id=$runId
