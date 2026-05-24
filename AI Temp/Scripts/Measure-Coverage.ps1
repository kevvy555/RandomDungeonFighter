# Parses OpenCover XML from dotnet test --collect:"XPlat Code Coverage"
param(
    [string]$CoverageXml,
    [string]$AssemblyFilter = "RandomDungeonFighter"
)

[xml]$doc = Get-Content -LiteralPath $CoverageXml
$summary = $doc.CoverageSession.Summary
Write-Host "Session line coverage: $($summary.sequenceCoverage)% ($($summary.visitedSequencePoints)/$($summary.numSequencePoints))"

$modules = @($doc.CoverageSession.Modules.Module)
foreach ($m in $modules) {
    if ($m.ModuleName -notlike "*$AssemblyFilter*") { continue }
    $ms = $m.Summary
    Write-Host "  $($m.ModuleName): $($ms.sequenceCoverage)%"
}

$fileStats = @{}
foreach ($m in $modules) {
    if ($m.ModuleName -notlike "*$AssemblyFilter*") { continue }
    foreach ($cls in @($m.Classes.Class)) {
        $file = $cls.FileRef -as [string]
        if (-not $file) { continue }
        foreach ($meth in @($cls.Methods.Method)) {
            foreach ($seq in @($meth.SequencePoints.SequencePoint)) {
                if ($seq.vc -eq 0) { continue }
                $uid = $seq.uid
                $f = $m.Files.File | Where-Object { $_.uid -eq $uid } | Select-Object -First 1
                if (-not $f) { continue }
                $path = $f.fullPath
                if (-not $fileStats.ContainsKey($path)) {
                    $fileStats[$path] = @{ visited = 0; total = 0 }
                }
                $fileStats[$path].total++
                if ($seq.vc -eq 1) { $fileStats[$path].visited++ }
            }
        }
    }
}

Write-Host "`nTop uncovered files (by missed sequence points):"
$fileStats.GetEnumerator() |
    ForEach-Object {
        $missed = $_.Value.total - $_.Value.visited
        [PSCustomObject]@{ Path = $_.Key; Missed = $missed; Total = $_.Value.total; Pct = if ($_.Value.total -gt 0) { [math]::Round(100.0 * $_.Value.visited / $_.Value.total, 1) } else { 0 } }
    } |
    Where-Object { $_.Missed -gt 0 } |
    Sort-Object Missed -Descending |
    Select-Object -First 20 |
    Format-Table -AutoSize
