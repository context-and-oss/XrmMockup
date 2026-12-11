# Validate only the selected pair and the annotation-backed package notes.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$release = Get-Content '.release/release.json' -Raw | ConvertFrom-Json
$config = Get-Content (Join-Path $PSScriptRoot 'config.json') -Raw | ConvertFrom-Json -AsHashtable
if (!$config.products.ContainsKey($release.product)) { throw 'Unknown product' }
$id = $config.products[$release.product].packageId
$notes = [IO.File]::ReadAllText((Join-Path $PWD '.release/notes.md'))
if ([string]::IsNullOrWhiteSpace($notes)) { throw 'Blank release notes' }
$files = @(Get-ChildItem '.release/packages' -File | Sort-Object Name)
$expected = @("$id.$($release.version).nupkg", "$id.$($release.version).snupkg")
if ($files.Count -ne 2 -or $files[0].Name -cne $expected[0] -or $files[1].Name -cne $expected[1]) { throw 'Expected only the selected package and matching symbols' }
foreach ($file in $files) {
    $archive = [IO.Compression.ZipFile]::OpenRead($file.FullName)
    try {
        $spec = @($archive.Entries | Where-Object { $_.FullName -match '^[^/]+\.nuspec$' })
        if ($spec.Count -ne 1) { throw 'Expected one nuspec' }
        $reader = [IO.StreamReader]::new($spec[0].Open())
        try { [xml]$xml = $reader.ReadToEnd() } finally { $reader.Dispose() }
        if ($xml.package.metadata.id -cne $id -or $xml.package.metadata.version -cne $release.version) { throw 'Package ID/version mismatch' }
        # NuGet trims surrounding whitespace; XML normalizes CRLF. Never substitute prose.
        if (([string]$xml.package.metadata.releaseNotes).Replace("`r`n", "`n").Trim() -cne $notes.Replace("`r`n", "`n").Trim()) { throw 'Package notes differ from the tag annotation' }
    } finally { $archive.Dispose() }
}
