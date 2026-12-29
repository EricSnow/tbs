# Reports Cobertura code coverage of the game assemblies (TBS.Core, TBS.UI and TBS.AI) as GitHub Actions
# annotations and a job summary, and fails if the game logic's line coverage is
# below the minimum. "Game logic" leaves out the screens and screen manager
# (drawing and menus), which need a running game and aren't unit tested, and code
# marked [ExcludeFromCodeCoverage].
param(
    [Parameter(Mandatory)][string]$ResultsDirectory,
    # Minimum line coverage of the game logic, in percent. 0 = report only.
    [double]$MinimumLineCoverage = 0
)

function Escape-Annotation([string]$text) {
    return $text.Replace('%', '%25').Replace("`r", '%0D').Replace("`n", '%0A')
}
function Percent([int]$covered, [int]$total) {
    if ($total -eq 0) { return 'n/a' }
    return '{0:N1}%' -f (100.0 * $covered / $total)
}

$file = Get-ChildItem -Path $ResultsDirectory -Filter *.cobertura.xml -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $file) {
    Write-Output "::error title=Code coverage::No coverage report was found in $ResultsDirectory, so coverage can't be checked."
    exit 1
}
[xml]$cobertura = Get-Content -Raw -Path $file.FullName
# TEMPORARY (#182): list Unit.cs lines no test reaches.
$unitHits = @{}
foreach ($c in $cobertura.coverage.packages.package.classes.class) {
    if ($c.filename -notlike '*Units*Unit.cs') { continue }
    foreach ($l in $c.lines.line) { $k = [int]$l.number; $unitHits[$k] = [Math]::Max([int]$unitHits[$k], [int]$l.hits) }
}
$unitHits.Keys | Where-Object { $unitHits[$_] -eq 0 } | Sort-Object | ForEach-Object { Write-Output "::warning title=Uncovered Unit.cs line::Unit.cs line $_" }

# Lines per class (compiler-generated nested classes count towards their parent),
# de-duplicated by file and line number.
$classes = @{}
foreach ($package in $cobertura.coverage.packages.package) {
    if ($package.name -notin @('TBS.Core', 'TBS.UI', 'TBS.AI')) { continue }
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
        Logic   = -not ($name.StartsWith('TBS.UI.Screens.') -or $name.StartsWith('TBS.UI.ScreenManagement.'))
    }
}

$all = $rows | Measure-Object -Property Total, Covered -Sum
$logic = $rows | Where-Object Logic | Measure-Object -Property Total, Covered -Sum
$allTotal = ($all | Where-Object Property -eq Total).Sum
$allCovered = ($all | Where-Object Property -eq Covered).Sum
$logicTotal = ($logic | Where-Object Property -eq Total).Sum
$logicCovered = ($logic | Where-Object Property -eq Covered).Sum

$summary = "Game logic: $(Percent $logicCovered $logicTotal) of lines ($logicCovered/$logicTotal). " +
           "Whole game (all assemblies): $(Percent $allCovered $allTotal) ($allCovered/$allTotal). " +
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

# Enforce the minimum.
if ($MinimumLineCoverage -gt 0) {
    $actual = if ($logicTotal) { 100.0 * $logicCovered / $logicTotal } else { 0 }
    $message = 'Game logic line coverage is {0:N1}%; the minimum is {1:N1}%.' -f $actual, $MinimumLineCoverage
    "`n**$message**" | Out-File -Append -FilePath $env:GITHUB_STEP_SUMMARY -Encoding utf8
    if ($actual -lt $MinimumLineCoverage) {
        Write-Output "::error title=Code coverage below the minimum::$message Add tests for the new code, or see the 'Coverage by class' notice for where coverage dropped."
        exit 1
    }
}
