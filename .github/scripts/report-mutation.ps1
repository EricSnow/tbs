# Reports a Stryker.NET JSON report as a notice and a job summary: the score, and
# the changes no test noticed. They never fail the run (#121).
param(
    [Parameter(Mandatory)][string]$ReportFile,
    [Parameter(Mandatory)][string]$Project
)

$report = Get-Content -Raw -Path $ReportFile | ConvertFrom-Json -AsHashtable
$counts = @{}
$missed = @()
$static = 0
foreach ($path in $report.files.Keys | Sort-Object) {
    foreach ($mutant in $report.files[$path].mutants) {
        # Values set once at start-up keep their original value in Stryker's reused test
        # process, so these "survive" even when a test checks them.
        if ($mutant.status -eq 'Survived' -and $mutant.static) { $static++; continue }
        $counts[$mutant.status] = 1 + $counts[$mutant.status]
        if ($mutant.status -in 'Survived', 'NoCoverage') {
            $missed += [pscustomobject]@{
                Place = "$(Split-Path $path -Leaf):$($mutant.location.start.line)"
                Status = $mutant.status
                Change = "$($mutant.mutatorName): $("$($mutant.replacement)" -replace '\s+', ' ')"
            }
        }
    }
}

# The score Stryker shows, without the static changes left out above.
$noticed = $counts['Killed'] + $counts['Timeout']
$total = $noticed + $missed.Count
$score = if ($total -gt 0) { '{0:0.0}%' -f (100 * $noticed / $total) } else { 'none' }
$summary = "$($Project): mutation score $score ($noticed of $total changes noticed by a test; $static static changes left out)"

Write-Output "::notice title=Mutation testing::$summary"
$missed | ForEach-Object { Write-Output "$($_.Status) $($_.Place) $($_.Change)" }

$lines = @("## Mutation testing", "", $summary, "", "The HTML report is in the run's artifacts. Changes no test noticed:", "")
$lines += $missed | Select-Object -First 200 | ForEach-Object { "- ``$($_.Place)`` $($_.Status): ``$($_.Change -replace '`', "'")``" }
if ($missed.Count -gt 200) { $lines += "- and $($missed.Count - 200) more" }
$lines | Out-File -Append -FilePath $env:GITHUB_STEP_SUMMARY -Encoding utf8
