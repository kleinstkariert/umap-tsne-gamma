$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$dll = Join-Path $root "lib\VL.DimensionReduction.dll"

& (Join-Path $root "scripts\build_deploy.ps1")

if (-not (Test-Path $dll)) {
    throw "Build output missing: $dll"
}

Write-Host ""
Write-Host "DLL built:"
Write-Host "  $dll"
Write-Host ""
Write-Host "IMPORTANT: Do NOT add Dependencies -> Nugets -> VL.DimensionReduction"
Write-Host "That VL nuget breaks Gamma compilation (__AdaptiveImplementations__ error)."
Write-Host ""
Write-Host "Use this instead in Gamma:"
Write-Host "  1. Quit Gamma completely"
Write-Host "  2. Remove VL.DimensionReduction from Dependencies -> Nugets (if present)"
Write-Host "  3. Optionally delete:"
Write-Host "     $env:LOCALAPPDATA\vvvv\gamma\nugets\VL.DimensionReduction.0.1.0-alpha"
Write-Host "  4. Start Gamma normally"
Write-Host "  5. Dependencies -> Files -> Add Existing -> select:"
Write-Host "     $dll"
Write-Host "     (UMAP.dll, Accord*.dll, MathNet.Numerics.dll must stay in the same lib\ folder)"
Write-Host "  6. Node browser -> category DimensionReduction"
Write-Host "  7. Open gamma\tests\Embed3D_CsvTest.vl"
Write-Host ""
Write-Host "If RandomSpread or core nodes broke: remove VL.DimensionReduction nuget, restart Gamma."
