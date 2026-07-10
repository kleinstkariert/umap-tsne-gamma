$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$nugetOut = Join-Path $root "deployment\output"
$gammaNugets = Join-Path $env:LOCALAPPDATA "vvvv\gamma\nugets"
$version = "0.1.0-alpha"

function Resolve-NuGetExe {
    if ($env:NUGET_EXE -and (Test-Path $env:NUGET_EXE)) { return $env:NUGET_EXE }
    $candidates = @(
        "C:\Program Files\vvvv\vvvv_gamma_7.2-win-x64\tools\NuGet.exe",
        "C:\Program Files\vvvv\vvvv_gamma_7.2-win-x64\packs\dependencies\tools\NuGet.exe"
    )
    foreach ($path in $candidates) {
        if (Test-Path $path) { return $path }
    }
    $onPath = Get-Command nuget -ErrorAction SilentlyContinue
    if ($onPath) { return $onPath.Source }
    throw "NuGet.exe not found. Set NUGET_EXE or install Gamma 7.2."
}

Write-Host "Step 1/2: build + pack..."
& (Join-Path $root "scripts\pack_vl_dimred.ps1")

$nuget = Resolve-NuGetExe
Write-Host "Step 2/2: install into Gamma nugets folder..."
Write-Host "  Target: $gammaNugets"

& $nuget install VL.DimensionReduction `
    -Version $version `
    -Source $nugetOut `
    -OutputDirectory $gammaNugets `
    -PreRelease `
    -DependencyVersion Ignore `
    -NonInteractive

$installed = Join-Path $gammaNugets "VL.DimensionReduction.$version"
if (-not (Test-Path (Join-Path $installed "lib\net8.0-windows7.0\VL.DimensionReduction.dll"))) {
    throw "Install failed: DLL missing in $installed"
}

Write-Host ""
Write-Host "Installed: $installed"
Write-Host ""
Write-Host "In Gamma:"
Write-Host "  1. Restart Gamma (or open a new document) if it was already running."
Write-Host "  2. Open your .vl patch."
Write-Host "  3. Menu: Dependencies -> Nugets -> VL.DimensionReduction"
Write-Host "  4. Open gamma\tests\Embed3D_CsvTest.vl and bang Reload / Compute."
