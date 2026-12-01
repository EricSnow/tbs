# Reports Cobertura code coverage of the game assembly (TBS) as GitHub Actions
# annotations and a job summary. "Game logic" leaves out the screens and screen
# manager (drawing and menus), which need a running game and aren't unit tested.
param([Parameter(Mandatory)][string]$ResultsDirectory)

function Escape-Annotation([string]$text) {
    return $text.Replace('%', '%25').Replace("`r", '%0D').Replace("`n", '%0A')
}
function Percent([int]$covered, [int]$total) {
    if ($total -eq 0) { return 'n/a' }
    return '{0:N1}%' -f (100.0 * $covered / $total)
}

$file = Get-ChildItem -Path $ResultsDirectory -Filter *.cobertura.xml -Recurse | Select-Object -First 1
[xml]$cobertura = Get-Content -Raw -Path $file.FullName

# Lines per class (compiler-generated nested classes count towards their parent),
# de-duplicated by file and line number.
$classes = @{}
foreach ($package in $cobertura.coverage.packages.package) {
    if ($package.name -ne 'TBS') { continue }
    foreach ($class in $package.classes.class) {
        # Nested and compiler-generated classes (Outer/Inner, Outer.<>c, Outer+Inner) count towards Outer.
        $name = $class.name -replace '[/+].*$', '' -replace '\.?<.*$', ''
        if (-not $classes.ContainsKey($name)) { $classes[$name] = @{} }
        foreach ($line in $class.lines.line) {
            $key = "$($class.filename):$($line.number)"
            $hit = [int]$line.hits -gt 0
            if (-not $classes[$name].ContainsKey($key) -or $hit) { $classes[$name][$key] = $hit }
        }
    }
}

$rows = foreach ($name in $classes.Keys) {
    $lines = $classes[$name].Values
    [pscustomobject]@{
        Class   = $name
        Total   = $lines.Count
        Covered = @($lines | Where-Object { $_ }).Count
        Logic   = -not ($name.StartsWith('TBS.Screens.') -or $name.StartsWith('TBS.ScreenManager.'))
    }
}

$all = $rows | Measure-Object -Property Total, Covered -Sum
$logic = $rows | Where-Object Logic | Measure-Object -Property Total, Covered -Sum
$allTotal = ($all | Where-Object Property -eq Total).Sum
$allCovered = ($all | Where-Object Property -eq Covered).Sum
$logicTotal = ($logic | Where-Object Property -eq Total).Sum
$logicCovered = ($logic | Where-Object Property -eq Covered).Sum

$summary = "Game logic: $(Percent $logicCovered $logicTotal) of lines ($logicCovered/$logicTotal). " +
           "Whole game assembly: $(Percent $allCovered $allTotal) ($allCovered/$allTotal). " +
           "Branch rate reported by the collector: $('{0:N1}%' -f (100 * [double]$cobertura.coverage.'branch-rate'))."
Write-Output "::notice title=Code coverage::$summary"

$table = $rows | Where-Object Logic | Sort-Object { if ($_.Total) { $_.Covered / $_.Total } else { 1 } }, Class |
    ForEach-Object { "$($_.Class): $(Percent $_.Covered $_.Total) ($($_.Covered)/$($_.Total))" }
Write-Output "::notice title=Coverage by class (game logic)::$(Escape-Annotation ($table -join "`n"))"

"## Code coverage`n`n$summary`n`n| Class | Lines | Coverage |`n|---|---|---|" |
    Out-File -Append -FilePath $env:GITHUB_STEP_SUMMARY -Encoding utf8
foreach ($r in ($rows | Sort-Object Class)) {
    "| $($r.Class) | $($r.Covered)/$($r.Total) | $(Percent $r.Covered $r.Total) |" |
        Out-File -Append -FilePath $env:GITHUB_STEP_SUMMARY -Encoding utf8
}
