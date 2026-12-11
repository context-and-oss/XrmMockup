# Synthetic archives exercise the actual validator without a feed or credentials.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$config = Get-Content (Join-Path $PSScriptRoot 'config.json') -Raw | ConvertFrom-Json -AsHashtable
$validator = Join-Path $PSScriptRoot 'validate-packages.ps1'
$pwsh = (Get-Process -Id $PID).Path
$root = Join-Path ([IO.Path]::GetTempPath()) ('annotation-package-test-' + [guid]::NewGuid())
$old = $PWD
function Write-Package([string]$Path, [string]$Id, [string]$Version, [string]$Notes) {
    if (Test-Path $Path) { Remove-Item $Path }
    $zip = [IO.Compression.ZipFile]::Open($Path, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $writer = [IO.StreamWriter]::new($zip.CreateEntry("$Id.nuspec").Open())
        $escaped = [Security.SecurityElement]::Escape($Notes)
        try { $writer.Write("<package><metadata><id>$Id</id><version>$Version</version><releaseNotes>$escaped</releaseNotes></metadata></package>") }
        finally { $writer.Dispose() }
    } finally { $zip.Dispose() }
}
function Assert-Validation([bool]$Valid) {
    $output = & $pwsh -NoProfile -File $validator 2>&1
    if (($LASTEXITCODE -eq 0) -ne $Valid) { throw "Unexpected package validator exit (expected valid=$Valid): $output" }
}
try {
    New-Item (Join-Path $root '.release/packages') -ItemType Directory -Force | Out-Null
    Set-Location $root
    foreach ($product in ($config.products.Keys | Sort-Object)) {
        Remove-Item '.release/packages/*' -Force -ErrorAction SilentlyContinue
        $id = $config.products[$product].packageId
        $version = '2.3.4-rc.1'
        $notes = '# Arbitrary annotation heading' + "`n`n" + 'Literal $$ $& $(command) <xml> & 日本語' + "`n"
        [IO.File]::WriteAllText((Join-Path $PWD '.release/notes.md'), $notes)
        @{ product = $product; tag = "$product-v$version"; version = $version } | ConvertTo-Json | Set-Content '.release/release.json'
        $package = Join-Path $PWD ".release/packages/$id.$version.nupkg"
        $symbols = Join-Path $PWD ".release/packages/$id.$version.snupkg"
        Write-Package $package $id $version $notes; Write-Package $symbols $id $version $notes
        Assert-Validation $true
        Write-Package $package $id $version $notes.Trim(); Assert-Validation $true
        Write-Package $package $id $version ($notes.Replace("`n", "`r`n")); Assert-Validation $true
        Write-Package $package $id $version 'Substitute generated notes'; Assert-Validation $false
        Write-Package $package $id $version $notes
        Write-Package $symbols $id $version 'Stale symbol notes'; Assert-Validation $false
        Write-Package $symbols $id $version $notes
        Write-Package $package $id '9.9.9' $notes; Assert-Validation $false
        Write-Package $package $id $version $notes
        Write-Package $symbols 'Other.Package' $version $notes; Assert-Validation $false
        Write-Package $symbols $id $version $notes
        'Unexpected package' | Set-Content '.release/packages/other.nupkg'; Assert-Validation $false
        Remove-Item '.release/packages/other.nupkg'
        Remove-Item $symbols; Assert-Validation $false
        Write-Package $symbols $id $version $notes
        [IO.File]::WriteAllText((Join-Path $PWD '.release/notes.md'), " `n`t"); Assert-Validation $false
    }
    Write-Output 'PASS: all three annotation-backed package/symbol pairs; substituted notes, blank notes, wrong ID/version and invalid pairs rejected'
} finally {
    Set-Location $old
    Remove-Item $root -Recurse -Force
}
$global:LASTEXITCODE = 0
