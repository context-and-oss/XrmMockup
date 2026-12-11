param([Parameter(Mandatory)][int]$PrNumber, [string]$ExpectedHeadSha)
$ErrorActionPreference = 'Stop'
$config = Get-Content (Join-Path $PSScriptRoot 'config.json') -Raw | ConvertFrom-Json -AsHashtable
function Assert-ProductLabels([string[]]$Labels) {
    $selected = @($config.products.Keys | Where-Object { "product:$_" -cin $Labels })
    if ('product:none' -cin $Labels) {
        if ($selected.Count) { throw 'product:none is exclusive; remove the product labels or product:none' }
        return
    }
    if (!$selected.Count) { throw ('Choose one or more of ' + (($config.products.Keys | Sort-Object | ForEach-Object { "product:$_" }) -join ', ') + ', or product:none') }
}
# Tests dot-source this file to exercise the policy without GitHub access.
if ($MyInvocation.InvocationName -eq '.') { return }
if ($PrNumber -le 0) { throw 'Expected a positive PR number' }
$raw = gh api "repos/$env:GITHUB_REPOSITORY/pulls/$PrNumber"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$pr = ($raw -join "`n") | ConvertFrom-Json
if ($ExpectedHeadSha -and $pr.head.sha -cne $ExpectedHeadSha) { throw 'Manual check must run on this PR head commit' }
Assert-ProductLabels @($pr.labels | ForEach-Object { $_.name })
Write-Output 'PASS: PR product labels (no change-type or title requirements)'
