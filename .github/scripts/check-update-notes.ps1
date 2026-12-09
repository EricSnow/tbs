# Checks that the update notes hang together (#63):
# - every page wiki/Update-*.md is listed in wiki/Home.md's update notes, and every
#   listed page exists;
# - README.md ends with "Last update: <date>, [<topic>](<link to the wiki page>)",
#   pointing at the newest note (the first one listed in wiki/Home.md).
# Problems are reported as annotations, and fail the step.
param(
	[string]$Root = '.'
)

$ErrorActionPreference = 'Stop'

$homePage = Get-Content -Raw -Encoding utf8 (Join-Path $Root 'wiki/Home.md')
$readme = Get-Content -Raw -Encoding utf8 (Join-Path $Root 'README.md')
$problems = @()

$entries = [regex]::Matches($homePage, '(?m)^\* (\d{4}-\d{2}-\d{2}): \[[^\]]+\]\(([^)]+)\)') |
	ForEach-Object { [pscustomobject]@{ Date = $_.Groups[1].Value; Page = [uri]::UnescapeDataString($_.Groups[2].Value) } }
$listed = @($entries | ForEach-Object { $_.Page })
$pages = @(Get-ChildItem (Join-Path $Root 'wiki') -Filter 'Update-*.md' | ForEach-Object { $_.BaseName })

foreach ($page in $pages) {
	if ($listed -notcontains $page) { $problems += "wiki/$page.md isn't listed in the update notes in wiki/Home.md." }
}
foreach ($page in $listed) {
	if ($pages -notcontains $page) { $problems += "wiki/Home.md lists '$page', but there is no wiki/$page.md." }
}

$last = [regex]::Match($readme, '(?m)^Last update: (\d{4}-\d{2}-\d{2}), \[[^\]]+\]\(https://github\.com/[^/]+/[^/]+/wiki/([^)]+)\)\s*$')
if (-not $last.Success) {
	$problems += 'README.md should end with "Last update: <date>, [<topic>](<link to its wiki page>)".'
}
elseif ($entries.Count -gt 0) {
	$newest = @($entries)[0]
	$linked = [uri]::UnescapeDataString($last.Groups[2].Value)
	if ($linked -ne $newest.Page -or $last.Groups[1].Value -ne $newest.Date) {
		$problems += "README.md's last update should be the newest update note: $($newest.Date), $($newest.Page)."
	}
}

if ($problems.Count -eq 0) {
	Write-Host "Update notes: $($pages.Count) pages, all listed; README.md points at the newest."
	exit 0
}
foreach ($problem in $problems) { Write-Host "::error title=Update notes::$problem" }
exit 1
