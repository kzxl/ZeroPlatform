param(
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$PackScope,
    [string]$VersionOverride,
    [string]$VersionSuffix = "dev.1"
)

$ErrorActionPreference = 'Stop'
$repoPath = (Resolve-Path -LiteralPath $RepoRoot).Path
$manifestPath = Join-Path $repoPath 'eng/subsystems.json'
$solutionPath = Join-Path $repoPath 'ZeroPlatform.slnx'
$coverageScript = Join-Path $PSScriptRoot 'verify-solution-coverage.ps1'

if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    Write-Error "Subsystem manifest not found at '$manifestPath'."
    exit 1
}

$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if (-not $manifest.subsystems -or $manifest.subsystems.Count -eq 0) {
    Write-Error "eng/subsystems.json contains no subsystem entries."
    exit 1
}

# 1. Verify directory coverage against eng/subsystems.json
$actualDirs = @(
    Get-ChildItem -LiteralPath $repoPath -Directory -Filter 'Zero*' |
        Select-Object -ExpandProperty Name |
        Sort-Object -Unique
)
$manifestNames = @($manifest.subsystems | ForEach-Object { "$($_.name)" } | Sort-Object -Unique)

$errors = New-Object System.Collections.Generic.List[string]
foreach ($d in $actualDirs) {
    if ($d -notin $manifestNames) { $errors.Add("UNREGISTERED_DIR: $d is missing from eng/subsystems.json") }
}
foreach ($m in $manifestNames) {
    if ($m -notin $actualDirs) { $errors.Add("STALE_MANIFEST_ENTRY: $m does not exist on disk") }
}

# 2. Verify duplicate scopes / versionProperties
$dupScopes = @($manifest.subsystems | Group-Object scope | Where-Object { $_.Count -gt 1 })
foreach ($ds in $dupScopes) { $errors.Add("DUPLICATE_SCOPE: $($ds.Name)") }
$dupProps = @($manifest.subsystems | Where-Object { $_.versionProperty } | Group-Object versionProperty | Where-Object { $_.Count -gt 1 })
foreach ($dp in $dupProps) { $errors.Add("DUPLICATE_VERSION_PROPERTY: $($dp.Name)") }

# 3. Verify solution coverage script
& pwsh -NoProfile -File $coverageScript -RepoRoot $repoPath
if ($LASTEXITCODE -ne 0) {
    $errors.Add("SOLUTION_COVERAGE_FAILED: verify-solution-coverage.ps1 exited with $LASTEXITCODE")
}

# Load ZeroPlatform.slnx registered project paths
[xml]$solution = Get-Content -LiteralPath $solutionPath -Raw
$registeredProjects = @(
    $solution.SelectNodes("//*[local-name()='Project']") |
        ForEach-Object { $_.GetAttribute('Path').Replace('\', '/') } |
        Where-Object { $_ } |
        Sort-Object -Unique
)

# 4. Validate each subsystem entry
$inTreeCount = 0
$totalInTreePackages = 0
foreach ($entry in $manifest.subsystems) {
    $subPath = Join-Path $repoPath $entry.path
    if ($entry.releaseMode -eq 'in-tree') {
        $inTreeCount++
        $totalInTreePackages += @($entry.packageIds).Count
        $propsPath = Join-Path $subPath 'Directory.Build.props'
        $changelogPath = Join-Path $subPath 'CHANGELOG.md'

        if (-not (Test-Path -LiteralPath $propsPath -PathType Leaf)) {
            $errors.Add("MISSING_PROPS: $($entry.name) ($propsPath)")
        } else {
            $propsRaw = Get-Content -LiteralPath $propsPath -Raw
            try { [void][xml]$propsRaw } catch { $errors.Add("INVALID_XML_PROPS: $($entry.name): $($_.Exception.Message)") }
            $vp = "$($entry.versionProperty)"
            $expectedOverrideLine = "<VersionPrefix Condition=""'`$($vp)' != ''"">`$($vp)</VersionPrefix>"
            if ($propsRaw -notmatch [regex]::Escape($expectedOverrideLine)) {
                $errors.Add("MISSING_VERSION_PROPERTY: $($entry.name) props missing $vp override")
            }
            if ($propsRaw -notmatch "<VersionPrefix\s+Condition=""'\$\(VersionPrefix\)' == ''"">([^<]+)</VersionPrefix>") {
                $errors.Add("MISSING_DEFAULT_VERSION_PREFIX: $($entry.name)")
            }
            if ($propsRaw -notmatch "<AssemblyVersion\s+Condition=""'\$\(AssemblyVersion\)' == ''"">([^<]+)</AssemblyVersion>") {
                $errors.Add("MISSING_ASSEMBLY_VERSION: $($entry.name)")
            }
            if ($propsRaw -notmatch "<UseLocalZeroPlatform\s+Condition=") {
                $errors.Add("MISSING_DUAL_MODE: $($entry.name) missing UseLocalZeroPlatform")
            }
            $vpIdx = $propsRaw.IndexOf('<VersionPrefix', [StringComparison]::Ordinal)
            $impIdx = $propsRaw.IndexOf('<Import', [StringComparison]::Ordinal)
            if ($impIdx -ge 0 -and ($vpIdx -lt 0 -or $vpIdx -gt $impIdx)) {
                $errors.Add("IMPORT_ORDER_VIOLATION: $($entry.name) must declare VersionPrefix before Import")
            }
        }

        if (-not (Test-Path -LiteralPath $changelogPath -PathType Leaf)) {
            $errors.Add("MISSING_CHANGELOG: $($entry.name)")
        } else {
            $clRaw = Get-Content -LiteralPath $changelogPath -Raw
            if ($clRaw -notmatch '(?m)^## Unreleased\b') {
                $errors.Add("MISSING_UNRELEASED_SECTION: $($entry.name)/CHANGELOG.md")
            }
        }

        foreach ($relProj in (@($entry.packableProjects) + @($entry.testProjects))) {
            $absProj = Join-Path $repoPath $relProj
            if (-not (Test-Path -LiteralPath $absProj -PathType Leaf)) {
                $errors.Add("MISSING_PROJECT_FILE: $($entry.name) -> $relProj")
            }
            if ($relProj -notin $registeredProjects) {
                $errors.Add("PROJECT_NOT_IN_SLNX: $($entry.name) -> $relProj")
            }
        }
    } elseif ($entry.releaseMode -eq 'npm') {
        $pkgJsonPath = Join-Path $subPath 'package.json'
        $changelogPath = Join-Path $subPath 'CHANGELOG.md'
        if (-not (Test-Path -LiteralPath $pkgJsonPath -PathType Leaf)) {
            $errors.Add("MISSING_PACKAGE_JSON: $($entry.name)")
        }
        if (-not (Test-Path -LiteralPath $changelogPath -PathType Leaf)) {
            $errors.Add("MISSING_CHANGELOG: $($entry.name)")
        }
    }
}

if ($errors.Count -gt 0) {
    foreach ($e in $errors) { Write-Output $e }
    Write-Error "Version governance verification failed with $($errors.Count) error(s)."
    exit 1
}

Write-Output "Version governance: $($manifest.subsystems.Count)/$($manifest.subsystems.Count) subsystems valid ($inTreeCount in-tree, $totalInTreePackages packable packages)."

# 5. Optional dry-run pack & whole-family lockstep check
if ($PackScope) {
    $scopeLower = $PackScope.Trim().ToLowerInvariant()
    $target = $manifest.subsystems | Where-Object { $_.scope -eq $scopeLower } | Select-Object -First 1
    if (-not $target) {
        Write-Error "PackScope '$PackScope' not found in eng/subsystems.json."
        exit 1
    }
    if ($target.releaseMode -ne 'in-tree') {
        Write-Error "PackScope '$PackScope' has releaseMode '$($target.releaseMode)' (only 'in-tree' supports NuGet pack check)."
        exit 1
    }

    $propsRaw = Get-Content -LiteralPath (Join-Path $repoPath (Join-Path $target.path 'Directory.Build.props')) -Raw
    [void]($propsRaw -match "<VersionPrefix\s+Condition=""'\$\(VersionPrefix\)' == ''"">([^<]+)</VersionPrefix>")
    $defaultPrefix = $Matches[1].Trim()
    $effectivePrefix = if ($VersionOverride) { $VersionOverride.Trim() } else { $defaultPrefix }
    $expectedVersion = if ($VersionSuffix) { "$effectivePrefix-$($VersionSuffix.Trim())" } else { $effectivePrefix }
    $expectedIds = @($target.packageIds)

    $tempOut = Join-Path ([IO.Path]::GetTempPath()) "zp-pack-verify-$scopeLower"
    if (Test-Path -LiteralPath $tempOut) { Remove-Item -LiteralPath $tempOut -Recurse -Force }
    New-Item -ItemType Directory -Path $tempOut -Force | Out-Null

    try {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        foreach ($proj in @($target.packableProjects)) {
            $packArgs = @('pack', (Join-Path $repoPath $proj), '-c', 'Release', '-o', $tempOut, '-v:m')
            if ($VersionOverride) { $packArgs += "-p:$($target.versionProperty)=$($VersionOverride.Trim())" }
            if ($VersionSuffix) { $packArgs += "-p:VersionSuffix=$($VersionSuffix.Trim())" }
            Write-Output "Packing $proj ($expectedVersion)..."
            & dotnet @packArgs
            if ($LASTEXITCODE -ne 0) {
                throw "dotnet pack failed for $proj (exit $LASTEXITCODE)."
            }
        }

        $nupkgs = @(Get-ChildItem -LiteralPath $tempOut -Filter '*.nupkg')
        $found = New-Object System.Collections.Generic.List[object]
        foreach ($pkg in $nupkgs) {
            $zip = [System.IO.Compression.ZipFile]::OpenRead($pkg.FullName)
            try {
                $nuspecEntry = $zip.Entries | Where-Object { $_.FullName -like '*.nuspec' } | Select-Object -First 1
                if (-not $nuspecEntry) { throw "Missing .nuspec in $($pkg.Name)" }
                $reader = New-Object System.IO.StreamReader($nuspecEntry.Open())
                try { [xml]$nuspec = $reader.ReadToEnd() } finally { $reader.Dispose() }
                $meta = $nuspec.package.metadata
                if ($expectedIds -contains "$($meta.id)") {
                    $deps = @($meta.dependencies.group.dependency) | Where-Object { $_ }
                    $found.Add([pscustomobject]@{ Id = "$($meta.id)"; Version = "$($meta.version)"; Deps = $deps })
                }
            } finally {
                $zip.Dispose()
            }
        }

        $missingIds = @($expectedIds | Where-Object { $id = $_; -not ($found | Where-Object { $_.Id -eq $id }) })
        if ($missingIds.Count -gt 0) {
            throw "Missing expected package(s) for scope '$scopeLower': $($missingIds -join ', ')"
        }
        $badVersions = @($found | Where-Object { $_.Version -ne $expectedVersion })
        if ($badVersions.Count -gt 0) {
            $details = ($badVersions | ForEach-Object { "$($_.Id)=$($_.Version)" }) -join ', '
            throw "Version mismatch for scope '$scopeLower' (expected $expectedVersion): $details"
        }

        $available = @{}
        foreach ($m in $found) { $available["$($m.Id)|$($m.Version)"] = $true }
        foreach ($m in $found) {
            foreach ($dep in $m.Deps) {
                if ($expectedIds -contains "$($dep.id)") {
                    if (-not $available.ContainsKey("$($dep.id)|$($dep.version)")) {
                        throw "Lockstep violation: $($m.Id) $($m.Version) requires $($dep.id) $($dep.version)."
                    }
                }
            }
        }

        Write-Output "PackScope '$scopeLower': $($found.Count)/$($expectedIds.Count) packages verified at $expectedVersion with 0 lockstep violations."
    } finally {
        if (Test-Path -LiteralPath $tempOut) {
            Remove-Item -LiteralPath $tempOut -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

exit 0
