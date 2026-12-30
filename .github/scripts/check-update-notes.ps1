# Checks that the update notes can be listed on the wiki's home page (#63, #161).
# The list itself is built when the wiki is published (build-wiki-home.ps1), so this
# checks what a pull request can still get wrong:
# - every page wiki/Update-*.md is named "Update-YYYY‐MM‐DD-<Topic>.md", with "‐" (U+2010)
#   in the date, which the wiki doesn't turn into spaces, and no colons;
# - its first line is "_Update YYYY-MM-DD: <title>_", with the date of its name;
# - wiki/Home.md has the marker line where the list goes.
# - wiki/Home.md has no list of its own, which would show every note twice.
# Problems are reported as annotations, and fail the step.
param(
    [string]$Root = '.'
)

$ErrorActionPreference = 'Stop'

$wiki = Join-Path $Root 'wiki'
$problems = @()
$pages = @(Get-ChildItem $wiki -Filter 'Update-*.md')

foreach ($page in $pages) {
    $name = $page.Name
    $nameMatch = [regex]::Match($name, '^Update-(\d{4})‐(\d{2})‐(\d{2})-([^:]+)\.md$')
    if (-not $nameMatch.Success) {
        $problems += "wiki/$name should be named ""Update-YYYY‐MM‐DD-<Topic-with-hyphens>.md"", with ""‐"" (U+2010) in the date, not ""-"", and no colons."
        continue
    }
    $date = '{0}-{1}-{2}' -f $nameMatch.Groups[1].Value, $nameMatch.Groups[2].Value, $nameMatch.Groups[3].Value
    $parsed = [datetime]::MinValue
    if (-not [datetime]::TryParseExact($date, 'yyyy-MM-dd', [cultureinfo]::InvariantCulture, 'None', [ref]$parsed)) {
        $problems += "wiki/${name}: $date isn't a date."
        continue
    }

    $first = [string](Get-Content -Encoding utf8 -TotalCount 1 $page.FullName)
    $titleMatch = [regex]::Match($first, '^_Update (\d{4}-\d{2}-\d{2}): (.*\S.*)_\s*$')
    if (-not $titleMatch.Success) {
        $problems += "wiki/$name should start with ""_Update ${date}: <title>_"", which the wiki's list of update notes shows."
    }
    elseif ($titleMatch.Groups[1].Value -ne $date) {
        $problems += "wiki/${name}'s first line has the date $($titleMatch.Groups[1].Value), but its name has $date."
    }
}

$homePage = Get-Content -Raw -Encoding utf8 (Join-Path $wiki 'Home.md')
if ([regex]::Matches($homePage, '(?m)^<!-- update-notes -->[ \t]*\r?$').Count -ne 1) {
    $problems += 'wiki/Home.md should have the line <!-- update-notes --> exactly once, where the list of update notes goes.'
}
# Merging an older branch can bring back the list people used to write by hand,
# and the wiki would then list those notes twice.
if ($homePage -match '(?m)^\* \d{4}-\d{2}-\d{2}: ') {
    $problems += 'wiki/Home.md should not list update notes itself: the Wiki workflow adds the list. Delete the lines that start with "* <date>:".'
}

if ($problems.Count -eq 0) {
    Write-Host "Update notes: $($pages.Count) pages, all with valid names and title lines."
    exit 0
}
foreach ($problem in $problems) { Write-Host "::error title=Update notes::$problem" }
exit 1
