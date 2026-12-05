param(
    [Parameter(Mandatory=$true)]
    [string]$MineITRoot
)
$ErrorActionPreference = 'Stop'
$source = Join-Path $MineITRoot 'Resources/Textures/Ground'
if (-not (Test-Path -LiteralPath $source -PathType Container)) { throw "MineIT ground textures not found: $source" }
$target = Join-Path $PSScriptRoot '../RandomDungeonFighter.Godot.Game/WorldEngineAssets/Ground'
New-Item -ItemType Directory -Force -Path $target | Out-Null
$names = @('Mountain','ForrestFloor','Wetland','Sand','IcePlains','CryogenicField','VolcanicRock','LavaPlain','AshCoveredGround','ToxicWasteland','Snow','SnowDustedRock','Grassland','RockyOutcrop','BeachSand','FrostedGravelRegolith','FrozenBrineCrust','DarkBasaltRock','AcidicMineralStainedMudCrust','WaterLake','MethaneLake','LavaLake','ToxicLake')
$missing = @()
foreach ($name in $names) {
    $file = "$name.png"
    $candidates = @((Join-Path $source $file),(Join-Path $source "Biome/$file"),(Join-Path $source "Liquids/$file"))
    $from = $candidates | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    if (-not $from) { $missing += $file; continue }
    $to = Join-Path $target $file
    Copy-Item -LiteralPath $from -Destination $to -Force
    if ((Get-FileHash -LiteralPath $from).Hash -ne (Get-FileHash -LiteralPath $to).Hash) { throw "Copy verification failed: $file" }
    Write-Host "Copied $file"
}
if ($missing.Count -gt 0) { Write-Warning ("Missing textures: " + ($missing -join ', ')) }
