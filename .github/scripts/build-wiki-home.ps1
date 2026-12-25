# Builds the list of update notes in wiki/Home.md from the pages themselves (#161),
# so pull requests no longer edit the same list and conflict there.
# - The marker line "<!-- update-notes -->" in wiki/Home.md is replaced with one line per
#   page wiki/Update-*.md: "* <date>: [<title>](<page>)".
# - The date and the title come from the page's first line, "_Update <date>: <title>_":
#   file names can't tell a hyphen in a title from a space.
# - Newest first. Pages with the same date are ordered by when git first saw them,
#   newest first, so the clone needs its history (fetch-depth: 0); pages git doesn't
#   know yet count as the newest. Ties left after that go by title.
# The wiki is published from the result; wiki/Home.md itself keeps only the marker.
param(
    [string]$Root = '.',
    # Where to write the page; by default over wiki/Home.md.
    [string]$OutFile
)

$ErrorActionPreference = 'Stop'

$marker = '<!-- update-notes -->'
$wiki = Join-Path $Root 'wiki'
$homePath = Join-Path $wiki 'Home.md'
if (-not $OutFile) { $OutFile = $homePath }

function Get-AddedTime([string]$file) {
    $relative = [IO.Path]::GetRelativePath($Root, $file)
    $times = @(git -C $Root log --follow --diff-filter=A --format=%ct -- $relative 2>$null)
    if ($LASTEXITCODE -ne 0 -or $times.Count -eq 0 -or -not $times[-1]) { return [long]::MaxValue }
    return [long]$times[-1]
}

$notes = foreach ($file in Get-ChildItem $wiki -Filter 'Update-*.md') {
    $first = Get-Content -Encoding utf8 -TotalCount 1 $file.FullName
    $match = [regex]::Match([string]$first, '^_Update (\d{4}-\d{2}-\d{2}): (.+)_\s*$')
    if (-not $match.Success) {
        throw "wiki/$($file.Name) should start with ""_Update <date>: <title>_""."
    }
    [pscustomobject]@{
        Date  = $match.Groups[1].Value
        Title = $match.Groups[2].Value
        Page  = $file.BaseName
        Added = Get-AddedTime $file.FullName
    }
}

$lines = @($notes |
    Sort-Object -Property @{ Expression = 'Date'; Descending = $true }, @{ Expression = 'Added'; Descending = $true }, 'Title' |
    ForEach-Object { "* $($_.Date): [$($_.Title)]($([uri]::EscapeDataString($_.Page)))" })

$homePage = Get-Content -Raw -Encoding utf8 $homePath
$markerLine = [regex]::new('(?m)^' + [regex]::Escape($marker) + '[ \t]*(?=\r?$)')
if ($markerLine.Matches($homePage).Count -ne 1) {
    throw "wiki/Home.md should have the line $marker exactly once, where the list goes."
}
$newline = if ($homePage.Contains("`r`n")) { "`r`n" } else { "`n" }
$built = $markerLine.Replace($homePage, ($lines -join $newline).Replace('$', '$$'))
[IO.File]::WriteAllText($OutFile, $built, [Text.UTF8Encoding]::new($false))

Write-Host "Built the list of $($lines.Count) update notes:"
$lines | ForEach-Object { Write-Host $_ }
