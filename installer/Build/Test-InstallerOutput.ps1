[CmdletBinding()]
param(
    [string]$DistributionDirectory = (Join-Path $PSScriptRoot '..\dist')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$dist = [IO.Path]::GetFullPath($DistributionDirectory)
$exePath = Join-Path $dist 'BotW-SavageWind-HybridTR-Setup.exe'
$hashPath = Join-Path $dist 'SHA256.txt'
if (-not (Test-Path -LiteralPath $exePath -PathType Leaf)) { throw "Installer EXE bulunamadi: $exePath" }
if (-not (Test-Path -LiteralPath $hashPath -PathType Leaf)) { throw "SHA256 dosyasi bulunamadi: $hashPath" }

$exe = Get-Item -LiteralPath $exePath
if ($exe.Length -lt 5MB) { throw "Installer beklenenden kucuk: $($exe.Length) bytes" }

$unexpectedFiles = @(
    Get-ChildItem -LiteralPath $dist -File |
        Where-Object { $_.Name -notin @('BotW-SavageWind-HybridTR-Setup.exe', 'SHA256.txt') }
)
if ($unexpectedFiles.Count -gt 0) {
    throw ("Single-file dagitim klasorunde beklenmeyen yan dosyalar var: " + (($unexpectedFiles.Name) -join ', '))
}

$checksumText = (Get-Content -LiteralPath $hashPath -Raw -Encoding UTF8).Trim()
$checksumMatch = [regex]::Match($checksumText, '^(?<hash>[a-fA-F0-9]{64})\s+BotW-SavageWind-HybridTR-Setup\.exe$')
if (-not $checksumMatch.Success) { throw 'SHA256.txt beklenen tek satirli checksum biciminde degil.' }
$expected = $checksumMatch.Groups['hash'].Value.ToLowerInvariant()
$actual = (Get-FileHash -LiteralPath $exePath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actual -cne $expected) { throw "Installer SHA-256 uyusmuyor. Beklenen: $expected; bulunan: $actual" }

# Confirm this is a 64-bit Windows GUI executable, not a console app or a
# truncated/non-PE artifact. This does not execute the installer.
$stream = [IO.File]::OpenRead($exePath)
$reader = $null
try {
    $reader = [IO.BinaryReader]::new($stream)
    if ($reader.ReadUInt16() -ne 0x5A4D) { throw 'EXE MZ basligini icermiyor.' }
    $stream.Position = 0x3C
    $peOffset = $reader.ReadInt32()
    if ($peOffset -lt 64 -or ($peOffset + 96) -gt $stream.Length) { throw 'PE baslik ofseti gecersiz.' }
    $stream.Position = $peOffset
    $signature = [Text.Encoding]::ASCII.GetString($reader.ReadBytes(4))
    if ($signature -ne ("PE" + [char]0 + [char]0)) { throw 'PE imzasi bulunamadi.' }
    $machine = $reader.ReadUInt16()
    $null = $reader.ReadUInt16()
    $null = $reader.ReadBytes(12)
    $optionalHeaderSize = $reader.ReadUInt16()
    $null = $reader.ReadUInt16()
    if ($machine -ne 0x8664) { throw ('Beklenmeyen PE mimarisi: 0x{0:X4}' -f $machine) }
    if ($optionalHeaderSize -lt 70) { throw 'PE optional header cok kisa.' }
    $optionalHeaderStart = $peOffset + 24
    $stream.Position = $optionalHeaderStart
    $magic = $reader.ReadUInt16()
    $stream.Position = $optionalHeaderStart + 68
    $subsystem = $reader.ReadUInt16()
    if ($magic -ne 0x20B) { throw ('Beklenen PE32+ basligi yok: 0x{0:X4}' -f $magic) }
    if ($subsystem -ne 2) { throw ('Installer GUI subsystem degil: {0}' -f $subsystem) }
}
finally {
    if ($null -ne $reader) { $reader.Dispose() } else { $stream.Dispose() }
}

$versionInfo = [Diagnostics.FileVersionInfo]::GetVersionInfo($exePath)
if ($versionInfo.FileVersion -ne '0.1.0.0') {
    throw "Installer FileVersion beklenmiyor: $($versionInfo.FileVersion)"
}
if ($versionInfo.ProductVersion -notmatch '0\.1\.0-beta\.6') {
    throw "Installer ProductVersion beklenmiyor: $($versionInfo.ProductVersion)"
}
Write-Host 'Installer build dogrulamasi basarili.'
Write-Host ("Boyut: {0:N0} bytes" -f $exe.Length)
Write-Host "SHA-256: $actual"
Write-Host ("FileVersion: {0}; ProductVersion: {1}" -f $versionInfo.FileVersion, $versionInfo.ProductVersion)
