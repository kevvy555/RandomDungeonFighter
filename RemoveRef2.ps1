$file = 'C:\Users\Kevin\source\repos\RandomDungeonFighter2\RandomDungeonFighter.Desktop\RandomDungeonFighter.Desktop.csproj'
$content = Get-Content $file -Raw
$content = $content -replace '<ProjectReference Include="\.\.\\RandomDungeonFighter\\RandomDungeonFighter\.csproj" />\r?\n', ''
$content = $content -replace '    <ProjectReference Include="\.\.\\RandomDungeonFighter\\RandomDungeonFighter\.csproj" />', ''
Set-Content $file $content
Write-Host 'Removed RandomDungeonFighter project reference'
