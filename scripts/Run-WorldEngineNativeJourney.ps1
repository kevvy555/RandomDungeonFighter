param(
    [Parameter(Mandatory=$true)][string]$GodotExecutable,
    [string]$EvidenceDirectory = (Join-Path (Get-Location) "world-lab-evidence"),
    [switch]$Headless,
    [switch]$Cut3
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root "RandomDungeonFighter.Godot.Game"
$env:RDF_WORLD_LAB_EVIDENCE = [IO.Path]::GetFullPath($EvidenceDirectory)
New-Item -ItemType Directory -Force -Path $env:RDF_WORLD_LAB_EVIDENCE | Out-Null
$resultPath = Join-Path $env:RDF_WORLD_LAB_EVIDENCE "result.json"
if (Test-Path $resultPath) { Remove-Item -LiteralPath $resultPath }
$argsList = @("--path", $project)
if ($Headless) { $argsList += "--headless" }
$argsList += "res://WorldLabNativeScenario.tscn"
if ($Cut3) { $argsList += @("--", "--cut3") }
# Deliberately no restore, build or managed test command here.
& $GodotExecutable @argsList
if ($LASTEXITCODE -ne 0) { throw "Native journey failed (exit $LASTEXITCODE). See evidence and Godot output." }
$resultPath = Join-Path $env:RDF_WORLD_LAB_EVIDENCE "result.json"
if (!(Test-Path $resultPath)) { throw "Native journey did not write result.json." }
$result = Get-Content $resultPath -Raw | ConvertFrom-Json
if (!$result.passed) { throw "Native journey reported failure." }
