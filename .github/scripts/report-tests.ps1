# Reports MSTest TRX results as GitHub Actions annotations and a job summary.
param([Parameter(Mandatory)][string]$ResultsDirectory)

function Escape-Annotation([string]$text) {
    # Workflow commands need %, CR and LF escaped.
    return $text.Replace('%', '%25').Replace("`r", '%0D').Replace("`n", '%0A')
}

$passed = 0; $failed = 0; $skipped = 0
$failures = @()
foreach ($file in Get-ChildItem -Path $ResultsDirectory -Filter *.trx -Recurse) {
    [xml]$trx = Get-Content -Raw -Path $file.FullName
    foreach ($result in $trx.TestRun.Results.UnitTestResult) {
        switch ($result.outcome) {
            'Passed' { $passed++ }
            'Failed' {
                $failed++
                $message = "$($result.Output.ErrorInfo.Message)"
                $stack = "$($result.Output.ErrorInfo.StackTrace)"
                $failures += [pscustomobject]@{ Name = $result.testName; Message = $message; Stack = $stack }
            }
            default { $skipped++ }
        }
    }
}

# GitHub shows at most 10 error annotations per step: one per failure for the
# first 9, then one listing the rest.
$shown = 0
foreach ($f in $failures) {
    if ($shown -lt 9) {
        $text = "$($f.Message)`n$($f.Stack)"
        if ($text.Length -gt 3000) { $text = $text.Substring(0, 3000) + '...' }
        Write-Output "::error title=Test failed: $($f.Name)::$(Escape-Annotation $text)"
    }
    $shown++
}
if ($failures.Count -gt 9) {
    $rest = ($failures | Select-Object -Skip 9 | ForEach-Object { "$($_.Name): $($_.Message)" }) -join "`n"
    if ($rest.Length -gt 6000) { $rest = $rest.Substring(0, 6000) + '...' }
    Write-Output "::error title=$($failures.Count - 9) more failed tests::$(Escape-Annotation $rest)"
}

$summary = "Tests: $passed passed, $failed failed, $skipped skipped"
Write-Output "::notice title=Tests::$summary"
"## Tests`n`n$summary`n" | Out-File -Append -FilePath $env:GITHUB_STEP_SUMMARY -Encoding utf8
foreach ($f in $failures) {
    "- **$($f.Name)**: $($f.Message)" | Out-File -Append -FilePath $env:GITHUB_STEP_SUMMARY -Encoding utf8
}
