$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Check-Pr.ps1') -PrNumber 1
foreach ($labels in @(@('product:core'), @('product:metadata'), @('product:permissions'), @('product:core', 'product:metadata'), @('product:core', 'product:metadata', 'product:permissions'), @('product:none'), @('product:core', 'change:anything'))) {
    Assert-ProductLabels $labels
}
foreach ($labels in @(@('unrelated'), @('product:unknown'), @('product:none', 'product:core'), @('product:CORE'))) {
    $failed = $false
    try { Assert-ProductLabels $labels } catch { $failed = $true }
    if (!$failed) { throw "Expected invalid product classification to fail: $labels" }
}
$failed = $false
try { Assert-ProductLabels @() } catch { $failed = $true }
if (!$failed) { throw 'Missing labels must fail' }
Write-Output 'PASS: product-only labels, shared products and exclusive product:none; no change-type requirements'
