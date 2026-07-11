$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$src = Join-Path $root "src\VL.DimensionReduction"
$pkg = Join-Path $root "deployment\VL.DimensionReduction"
$out = Join-Path $root "deployment\output"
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

$nuget = Resolve-NuGetExe
Write-Host "Using NuGet: $nuget"

& (Join-Path $root "scripts\build_deploy.ps1")

$dll = Join-Path $root "lib\VL.DimensionReduction.dll"
if (-not (Test-Path $dll)) { throw "Missing: $dll" }

$libOut = Join-Path $pkg "lib\net8.0-windows7.0"
New-Item -ItemType Directory -Force -Path $libOut, (Join-Path $pkg "docs") | Out-Null

# Copy main DLL plus runtime dependencies (Gamma probes the lib folder).
$depSkip = @("VL.", "Stride.", "Microsoft.", "System.", "NuGet.", "ServiceWire", "CommunityToolkit.")
Get-ChildItem (Join-Path $root "lib") -File | ForEach-Object {
    if ($_.Extension -eq ".dll") {
        Copy-Item -Force $_.FullName (Join-Path $libOut $_.Name)
    }
}
# Also copy config if present
$config = Join-Path $root "lib\Accord.dll.config"
if (Test-Path $config) { Copy-Item -Force $config (Join-Path $libOut "Accord.dll.config") }
Copy-Item -Force (Join-Path $src "VL.DimensionReduction.vl") (Join-Path $pkg "VL.DimensionReduction.vl")
Copy-Item -Force (Join-Path $pkg "docs\README.md") (Join-Path $pkg "docs\README.md") -ErrorAction SilentlyContinue
if (-not (Test-Path (Join-Path $pkg "docs\README.md"))) {
    Copy-Item -Force (Join-Path $root "README.md") (Join-Path $pkg "docs\README.md")
}

New-Item -ItemType Directory -Force -Path $out | Out-Null
& $nuget pack (Join-Path $pkg "VL.DimensionReduction.nuspec") -OutputDirectory $out -Version $version -Properties Configuration=Release
Write-Host "Package: $out\VL.DimensionReduction.$version.nupkg"
