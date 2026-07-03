# Build VL.DimensionReduction and deploy to lib\ (Gamma file reference).
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$libDll = Join-Path $root "lib\VL.DimensionReduction.dll"

Write-Host "Quit vvvv Gamma before building (unlocks lib\VL.DimensionReduction.dll)."
Write-Host ""

dotnet build (Join-Path $root "src\VL.DimensionReduction\VL.DimensionReduction.csproj") -c Release --no-incremental
if ($LASTEXITCODE -ne 0) { throw "VL.DimensionReduction build failed" }

if (-not (Test-Path $libDll)) { throw "Deploy failed: missing $libDll" }

$final = Get-Item $libDll
Write-Host ""
Write-Host "Deployed: lib\VL.DimensionReduction.dll ($($final.Length) bytes, $($final.LastWriteTime))"
