$csprojPath = 'C:\Users\Kevin\source\repos\RandomDungeonFighter2\RandomDungeonFighter.Desktop\RandomDungeonFighter.Desktop.csproj'
[xml]$xml = Get-Content $csprojPath

$nodesToRemove = $xml.SelectNodes('//ProjectReference[@Include="../RandomDungeonFighter/RandomDungeonFighter.csproj"]')
foreach ($node in $nodesToRemove) {
    $node.ParentNode.RemoveChild($node) | Out-Null
}

$xml.Save($csprojPath)
Write-Host "Successfully removed RandomDungeonFighter project reference"
