# Build VL.DimensionReduction and deploy main DLL + runtime dependencies to lib\.
# Gamma file references only the main DLL, but the CLR probes lib\ for UMAP, Accord, MathNet, etc.
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$proj = Join-Path $root "src\VL.DimensionReduction\VL.DimensionReduction.csproj"
$libDir = Join-Path $root "lib"
$buildOut = Join-Path $root "src\VL.DimensionReduction\bin\Release\net8.0-windows"

Write-Host "Quit vvvv Gamma before building (unlocks lib\VL.DimensionReduction.dll)."
Write-Host ""

dotnet build $proj -c Release --no-incremental
if ($LASTEXITCODE -ne 0) { throw "VL.DimensionReduction build failed" }

$builtDll = Join-Path $buildOut "VL.DimensionReduction.dll"
if (-not (Test-Path $builtDll)) { throw "Build output missing: $builtDll" }

New-Item -ItemType Directory -Force -Path $libDir | Out-Null

$skipPrefixes = @(
    "VL.",
    "Stride.",
    "Microsoft.Extensions.",
    "Microsoft.Win32.",
    "System.",
    "NuGet.",
    "ServiceWire",
    "CommunityToolkit."
)

$copied = 0
Get-ChildItem $buildOut -File | ForEach-Object {
    $name = $_.Name
    if ($name -match '\.(dll|deps\.json|config)$') {
        $skip = $false
        foreach ($prefix in $skipPrefixes) {
            if ($name.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
                $skip = $true
                break
            }
        }
        if (-not $skip) {
            $dest = Join-Path $libDir $name
            try {
                Copy-Item -Force $_.FullName $dest -ErrorAction Stop
                $copied++
            }
            catch {
                if (-not (Test-Path $dest)) { throw }
            }
        }
    }
}

$mainDest = Join-Path $libDir "VL.DimensionReduction.dll"
try {
    Copy-Item -Force $builtDll $mainDest -ErrorAction Stop
}
catch {
    Write-Warning "Could not update VL.DimensionReduction.dll (Gamma may have it open). Dependency DLLs were refreshed."
    if (-not (Test-Path $mainDest)) { throw $_ }
}
$deps = Join-Path $buildOut "VL.DimensionReduction.deps.json"
if (Test-Path $deps) { Copy-Item -Force $deps (Join-Path $libDir "VL.DimensionReduction.deps.json") }
$pdb = Join-Path $buildOut "VL.DimensionReduction.pdb"
if (Test-Path $pdb) { Copy-Item -Force $pdb (Join-Path $libDir "VL.DimensionReduction.pdb") }

$required = @("UMAP.dll", "Accord.dll", "Accord.MachineLearning.dll", "Accord.Math.dll", "Accord.Math.Core.dll", "Accord.Statistics.dll", "MathNet.Numerics.dll")
$missing = @()
foreach ($dll in $required) {
    if (-not (Test-Path (Join-Path $libDir $dll))) { $missing += $dll }
}
if ($missing.Count -gt 0) {
    throw "Deploy incomplete. Missing in lib: $($missing -join ', ')"
}

$final = Get-Item (Join-Path $libDir "VL.DimensionReduction.dll")
Write-Host ""
Write-Host "Deployed to lib folder. Dependency file count: $copied"
Get-ChildItem $libDir -Filter "*.dll" | ForEach-Object { Write-Host "  $($_.Name)" }
Write-Host ""
Write-Host "Main DLL: lib\VL.DimensionReduction.dll size $($final.Length)"
Write-Host ""
Write-Host "Gamma: Dependencies -> Files -> Add Existing -> lib\VL.DimensionReduction.dll"
Write-Host "Keep all DLLs in lib\ together. Do not copy only the main DLL."
