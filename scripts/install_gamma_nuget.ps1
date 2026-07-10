$ErrorActionPreference = "Stop"
Write-Host "WARNING: install_gamma_nuget.ps1 installs a VL nuget that BREAKS Gamma compile."
Write-Host "Use scripts\install_gamma.ps1 instead (DLL file reference)."
Write-Host ""
& (Join-Path (Split-Path $PSScriptRoot -Parent) "scripts\install_gamma.ps1")
