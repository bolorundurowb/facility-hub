param(
    [Parameter(Mandatory)]
    [string]$BaseSha
)

$ErrorActionPreference = 'Stop'
$projectPath = 'src/FacilityHub/facilityhub.csproj'
$versionPattern = '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$'

[xml]$currentProject = Get-Content -Raw $projectPath
$currentVersion = $currentProject.Project.PropertyGroup.Version | Where-Object { $_ }
if ($currentVersion -isnot [string] -or $currentVersion -notmatch $versionPattern) {
    throw 'Set one release Version in facilityhub.csproj using major.minor.patch.'
}

$baseContent = git show "${BaseSha}:$projectPath"
if ($LASTEXITCODE -ne 0) {
    throw "Could not read the project at $BaseSha."
}

[xml]$baseProject = $baseContent -join "`n"
$baseVersion = $baseProject.Project.PropertyGroup.Version | Where-Object { $_ }
if (-not $baseVersion) {
    # The last release before introducing project versioning was 0.2.0.
    $baseVersion = '0.2.0'
}

if ($baseVersion -isnot [string] -or $baseVersion -notmatch $versionPattern) {
    throw 'The base project has an invalid release version.'
}

if ([version]$currentVersion -le [version]$baseVersion) {
    throw "Release version $currentVersion must be greater than $baseVersion."
}

$existingTag = git tag --list $currentVersion
if ($existingTag) {
    $tagCommit = git rev-parse "refs/tags/$currentVersion^{commit}"
    $currentCommit = git rev-parse HEAD
    if ($tagCommit -ne $currentCommit) {
        throw "Release tag $currentVersion already points to another commit."
    }
}

Write-Output $currentVersion
