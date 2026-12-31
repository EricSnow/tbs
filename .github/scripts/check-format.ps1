# Checks the whitespace of the .cs files a change adds or edits (#218): tabs, CRLF
# line endings, no trailing spaces and a final newline, as .editorconfig says.
# Only changed files are checked, so older files that differ are left alone until
# someone edits them, as AGENTS.md asks ("don't reformat untouched code").
#
# A file may have a byte order mark or not (AGENTS.md: "keep whichever the file
# has"), although .editorconfig says charset = utf-8-bom for new files. dotnet format
# would demand a BOM, so the check runs on copies of the committed files, next to a
# copy of .editorconfig without its charset lines.
#
# Problems are reported as annotations, and fail the step. To fix a file locally:
#   dotnet format whitespace --folder . --include <file>
param(
    # The commit to compare with: the pull request's base branch, or on master the
    # commit before the push. Empty: the commit before HEAD.
    [string]$Base = '',
    [string]$Root = '.'
)

$ErrorActionPreference = 'Stop'

function Escape-Annotation([string]$text) {
    return $text.Replace('%', '%25').Replace("`r", '%0D').Replace("`n", '%0A')
}

Push-Location $Root
try {
    # An empty base, or one Git doesn't know (a new branch pushes "000...0").
    if ($Base -eq '' -or $Base -match '^0+$') { $Base = 'HEAD~1' }
    $files = @(git diff --name-only --diff-filter=AM "$Base...HEAD" -- '*.cs')
    if ($LASTEXITCODE -ne 0) {
        Write-Host "::error title=Whitespace::Couldn't list the files changed since $Base."
        exit 1
    }
    if ($files.Count -eq 0) {
        Write-Host "Whitespace: no .cs files changed since $Base."
        exit 0
    }
    Write-Host "Whitespace: checking $($files.Count) .cs files changed since ${Base}:"
    $files | ForEach-Object { Write-Host "  $_" }

    $copy = Join-Path ([IO.Path]::GetTempPath()) "tbs-format-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory $copy | Out-Null
    $editorConfig = Get-Content -Encoding utf8 '.editorconfig' | Where-Object { $_ -notmatch '^\s*charset\s*=' }
    Set-Content -Encoding utf8 -Path (Join-Path $copy '.editorconfig') -Value $editorConfig
    # The files as committed, not as checked out: Git for Windows (and so the CI
    # runner) turns LF into CRLF on checkout (core.autocrlf), which would hide them.
    $archive = Join-Path $copy 'files.tar'
    git -c core.autocrlf=false archive --format=tar --output $archive HEAD -- $files
    if ($LASTEXITCODE -ne 0) {
        Write-Host "::error title=Whitespace::Couldn't read the committed files."
        exit 1
    }
    tar -xf $archive -C $copy
    if ($LASTEXITCODE -ne 0) {
        Write-Host "::error title=Whitespace::Couldn't unpack the committed files."
        exit 1
    }
    Remove-Item $archive

    # Run in the copy, so the paths in --include are relative to the folder checked.
    $report = Join-Path $copy 'report'
    Push-Location $copy
    try {
        $output = dotnet format whitespace . --folder --verify-no-changes --include $files --report $report 2>&1 | ForEach-Object { "$_" }
        $exitCode = $LASTEXITCODE
    }
    finally {
        Pop-Location
    }
    $output | ForEach-Object { Write-Host $_ }

    if ($exitCode -eq 0) {
        Write-Host "Whitespace: all $($files.Count) files are formatted as .editorconfig says."
        exit 0
    }

    $reportFile = Join-Path $report 'format-report.json'
    if (-not (Test-Path $reportFile)) {
        $text = ($output | Select-Object -Last 30) -join "`n"
        Write-Host "::error title=Whitespace check failed (exit code $exitCode)::$(Escape-Annotation $text)"
        exit 1
    }

    # One annotation per file, on its first problem, listing what is wrong.
    $fullCopy = (Resolve-Path $copy).Path.TrimEnd('\', '/')
    foreach ($document in @(Get-Content -Raw -Encoding utf8 $reportFile | ConvertFrom-Json)) {
        $path = $document.FilePath.Substring($fullCopy.Length).TrimStart('\', '/').Replace('\', '/')
        $changes = @($document.FileChanges)
        $first = $changes | Sort-Object LineNumber | Select-Object -First 1
        $kinds = ($changes | ForEach-Object { $_.FormatDescription } | Select-Object -Unique) -join '; '
        $message = "$($changes.Count) whitespace problems ($kinds). Fix them with: dotnet format whitespace --folder . --include $path"
        Write-Host "::error file=$path,line=$($first.LineNumber),title=Whitespace::$(Escape-Annotation $message)"
    }
    exit 1
}
finally {
    Pop-Location
}
