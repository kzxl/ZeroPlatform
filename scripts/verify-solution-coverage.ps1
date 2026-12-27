param(
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'
$repoPath = (Resolve-Path -LiteralPath $RepoRoot).Path
$solutionPath = Join-Path $repoPath 'ZeroPlatform.slnx'

if (-not (Test-Path -LiteralPath $solutionPath -PathType Leaf)) {
    Write-Error "ZeroPlatform.slnx was not found at '$solutionPath'."
    exit 1
}

$excludedPathPattern = '(?i)(?:^|[\\/])(?:ZeroUI|ZeroPrimitives|obj|bin)(?:[\\/]|$)'
$excludedProjectPattern = '(?i)(Benchmarks|Samples|Demo)'
$discoveredProjects = @(
    Get-ChildItem -LiteralPath $repoPath -Directory -Filter 'Zero*' |
        Where-Object { $_.Name -notin @('ZeroUI', 'ZeroPrimitives') } |
        ForEach-Object {
            $modulePath = $_.FullName
            foreach ($area in @('src', 'tests')) {
                $areaPath = Join-Path $modulePath $area
                if (Test-Path -LiteralPath $areaPath -PathType Container) {
                    Get-ChildItem -LiteralPath $areaPath -Filter '*.csproj' -File -Recurse |
                        Where-Object {
                            $_.FullName -notmatch $excludedPathPattern -and
                            $_.Name -notmatch $excludedProjectPattern
                        }
                }
            }
        } |
        ForEach-Object {
            [IO.Path]::GetRelativePath($repoPath, $_.FullName).Replace('\', '/')
        } |
        Sort-Object -Unique
)

try {
    [xml]$solution = Get-Content -LiteralPath $solutionPath -Raw
} catch {
    Write-Error "Could not parse ZeroPlatform.slnx: $($_.Exception.Message)"
    exit 1
}

$registeredProjects = @(
    $solution.SelectNodes("//*[local-name()='Project']") |
        ForEach-Object { $_.GetAttribute('Path').Replace('\', '/') } |
        Where-Object { $_ } |
        Sort-Object -Unique
)

$missingProjects = @($discoveredProjects | Where-Object { $_ -notin $registeredProjects })
if ($missingProjects.Count -gt 0) {
    foreach ($project in $missingProjects) {
        Write-Output "MISSING_FROM_SLNX $project"
    }
    Write-Output "Solution coverage: $($discoveredProjects.Count - $missingProjects.Count)/$($discoveredProjects.Count) projects registered."
    exit 1
}

Write-Output "Solution coverage: $($discoveredProjects.Count)/$($discoveredProjects.Count) production and unit-test projects registered in ZeroPlatform.slnx."
exit 0
