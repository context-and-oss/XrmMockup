$ErrorActionPreference = 'Stop'
node --test (Join-Path $PSScriptRoot 'Test-Release.mjs')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& (Join-Path $PSScriptRoot 'Test-Packages.ps1')
& (Join-Path $PSScriptRoot 'Test-ProductLabels.ps1')
