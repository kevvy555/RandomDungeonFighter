param(
    [Parameter(Mandatory=$true)][string]$Godot,
    [string]$Destination = (Join-Path $PSScriptRoot "../artifacts/godot-windows")
)
$ErrorActionPreference = "Stop"
$project = $PSScriptRoot
$repo = Split-Path $project -Parent
$version = & $Godot --version
if ($LASTEXITCODE -ne 0 -or "$version" -notmatch '^4\.5\.1.*mono') {
    throw "Godot 4.5.1 .NET required; found $version"
}
$destination = [System.IO.Path]::GetFullPath($Destination)
if (Test-Path $destination) {
    if (Get-ChildItem $destination -Force | Select-Object -First 1) {
        throw "Export destination must be empty; refusing to overwrite $destination"
    }
} else {
    New-Item -ItemType Directory -Path $destination | Out-Null
}
$exe = Join-Path $destination "RandomDungeonFighter.exe"
& $Godot --headless --path $project --export-release "Windows Desktop" $exe
if ($LASTEXITCODE -ne 0 -or !(Test-Path $exe)) {
    throw "Godot Windows release export failed"
}
$managed = @(Get-ChildItem $destination -Recurse -File -Filter "RandomDungeonFighter.Godot.Game.dll")
if ($managed.Count -ne 1) {
    throw "Expected exactly one external managed game assembly; found $($managed.Count)"
}
# AppContext.BaseDirectory is the managed assembly directory for the exported .NET host.
# Also provision the executable directory to support the editor/host resolver.
$roots = @($destination, $managed[0].Directory.FullName) | Select-Object -Unique
$dataSource = Join-Path $repo "RandomDungeonFighter.DAL/Data"
$soundSource = Join-Path $repo "RandomDungeonFighter.GraphicsEngine/Content/Sounds"
$textureSource = Join-Path $repo "RandomDungeonFighter.GraphicsEngine/Content/Images"
$definitionFiles = @("species/human.json","species/orc.json","InjuryEffects/generic.json","InjuryEffects/human.json","InjuryEffects/orc.json")
$soundGroups = @{
    "05_door_open"=2; "06_door_close"=2; "07_human_atk_sword"=3;
    "11_human_damage"=3; "16_human_walk_stone"=3; "17_orc_atk_sword"=3;
    "21_orc_damage"=3; "25_orc_walk_stone"=3; "26_sword_hit"=3; "27_sword_miss"=3
}
foreach ($root in $roots) {
    foreach ($relative in $definitionFiles) {
        $source = Join-Path $dataSource $relative
        $target = Join-Path (Join-Path $root "Data") $relative
        if (!(Test-Path $source -PathType Leaf) -or (Get-Item $source).Length -eq 0) { throw "Missing required definition: $source" }
        New-Item -ItemType Directory -Path (Split-Path $target -Parent) -Force | Out-Null
        Copy-Item $source $target -Force
    }
    foreach ($group in @("Dungeon","Tiles","Creatures")) {
        $source = Join-Path $textureSource $group
        $target = Join-Path (Join-Path $root "Textures") $group
        if (!(Test-Path $source -PathType Container)) { throw "Missing texture source: $source" }
        Get-ChildItem $source -Recurse -File -Filter "*.png" | ForEach-Object {
            $relative = $_.FullName.Substring($source.Length).TrimStart([char[]]@("/","\"))
            $file = Join-Path $target $relative
            New-Item -ItemType Directory -Path (Split-Path $file -Parent) -Force | Out-Null
            Copy-Item $_.FullName $file -Force
        }
    }
    $targetSounds = Join-Path $root "Sounds"
    New-Item -ItemType Directory -Path $targetSounds -Force | Out-Null
    foreach ($group in $soundGroups.Keys) {
        for ($i=1; $i -le $soundGroups[$group]; $i++) {
            $file = "${group}_$i.wav"
            $source = Join-Path $soundSource $file
            if (!(Test-Path $source -PathType Leaf) -or (Get-Item $source).Length -eq 0) { throw "Missing required sound: $source" }
            Copy-Item $source (Join-Path $targetSounds $file) -Force
        }
    }
}
Write-Output "Exported offline Windows package: $destination"
