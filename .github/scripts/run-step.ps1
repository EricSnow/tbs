# Runs a command and, if it fails, reports its errors (or the end of its output)
# as a GitHub Actions annotation, so the failure is visible on the pull request.
param(
    [Parameter(Mandatory)][string]$Title,
    [Parameter(Mandatory)][string]$Command
)

function Escape-Annotation([string]$text) {
    return $text.Replace('%', '%25').Replace("`r", '%0D').Replace("`n", '%0A')
}

$output = cmd /c "$Command 2>&1" | ForEach-Object { "$_" }
$exitCode = $LASTEXITCODE
$output | ForEach-Object { Write-Host $_ }

if ($exitCode -ne 0) {
    # Prefer compiler/MSBuild error lines; otherwise show the last lines of output.
    $errors = @($output | Where-Object { $_ -match '\berror\b' } | Select-Object -Unique)
    $lines = if ($errors.Count -gt 0) { $errors | Select-Object -First 60 } else { $output | Select-Object -Last 60 }
    $text = ($lines -join "`n")
    if ($text.Length -gt 12000) { $text = $text.Substring(0, 12000) + '...' }
    Write-Output "::error title=$Title failed (exit code $exitCode)::$(Escape-Annotation $text)"
    exit $exitCode
}
