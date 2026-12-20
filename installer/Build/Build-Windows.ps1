[CmdletBinding()]
param(
    [string]$UpdateRepositoryOwner = 'YellowRed1705',
    [string]$Version = 'v0.1.0-beta.8',
    [switch]$PreparePayloadOnly
)
$ErrorActionPreference = 'Stop'
$versionMatch = [regex]::Match($Version, '^v?(?<major>\d+)\.(?<minor>\d+)\.(?<patch>\d+)-beta\.(?<beta>\d+)$')
if (-not $versionMatch.Success) { throw "Beta sürüm etiketi geçersiz: $Version" }
$appVersion = $Version -replace '^[vV]', ''
$coreVersion = "$($versionMatch.Groups['major'].Value).$($versionMatch.Groups['minor'].Value).$($versionMatch.Groups['patch'].Value)"

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$root = Split-Path -Parent $PSScriptRoot
$app = Join-Path $root 'App'
$payloadDir = Join-Path $root 'Payload'
$vendor = Join-Path $root 'Vendor'
$dist = Join-Path $root 'dist'
$work = Join-Path $PSScriptRoot '_work'
New-Item -ItemType Directory -Force -Path $vendor, $payloadDir | Out-Null
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force -Path $work | Out-Null

$sourceRepository = 'https://github.com/YusufAlisan53/BotW-SavageWind-Turkce.git'
$sourceArchiveUrl = 'https://codeload.github.com/YusufAlisan53/BotW-SavageWind-Turkce/zip/refs/tags/v1.3.0'
$sourceRawBase = 'https://raw.githubusercontent.com/YusufAlisan53/BotW-SavageWind-Turkce/v1.3.0'
$tag = 'v1.3.0'
$expectedCommit = '06654862829f7b9947f6dcbea3aed3cd5b1b75f9'
$headers = @{ 'User-Agent' = 'BotW-SavageWind-HybridTR-Builder/0.1.0' }

try {
    # 1) Confirm the immutable upstream source tag without the REST API quota.
    $git = Get-Command git.exe -ErrorAction SilentlyContinue
    if (-not $git) { $git = Get-Command git -ErrorAction SilentlyContinue }
    if (-not $git) { throw 'Git komutu bulunamadı; kaynak etiketi doğrulanamadı.' }
    $tagRefs = @(& $git.Source ls-remote --tags $sourceRepository "refs/tags/$tag" "refs/tags/$tag^{}" 2>&1)
    $gitExitCode = $LASTEXITCODE
    if ($gitExitCode -ne 0) {
        $gitDetails = (($tagRefs | ForEach-Object { [string]$_ }) -join ' ').Trim()
        throw "Orijinal kaynak etiketi Git üzerinden okunamadı (exit $gitExitCode): $gitDetails"
    }
    $directTagCommit = $null
    $peeledTagCommit = $null
    $tagPattern = '^(?<sha>[0-9a-fA-F]{40})\s+refs/tags/' + [regex]::Escape($tag) + '(?<peeled>\^\{\})?$'
    foreach ($line in $tagRefs) {
        $match = [regex]::Match([string]$line, $tagPattern)
        if (-not $match.Success) { continue }
        if ($match.Groups['peeled'].Success) { $peeledTagCommit = $match.Groups['sha'].Value.ToLowerInvariant() }
        else { $directTagCommit = $match.Groups['sha'].Value.ToLowerInvariant() }
    }
    $verifiedTagCommit = if ($peeledTagCommit) { $peeledTagCommit } else { $directTagCommit }
    if (-not $verifiedTagCommit) { throw "Orijinal kaynak etiketi bulunamadı: $tag" }
    if ($verifiedTagCommit -ne $expectedCommit) {
        throw "Orijinal çeviri kaynağı beklenen commit değil: $verifiedTagCommit"
    }

    # 2) Expand Step 01 and prepare a clean installer payload.
    $step1Zip = Join-Path $payloadDir 'STEP01-Dual-Mod-Source-Payload.zip'
    if (-not (Test-Path $step1Zip)) { throw "1. adım kaynak ZIP'i bulunamadı: $step1Zip" }
    $step1Extract = Join-Path $work 'step1'
    Expand-Archive -LiteralPath $step1Zip -DestinationPath $step1Extract -Force
    $step1Roots = @(Get-ChildItem -LiteralPath $step1Extract -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'PAYLOAD-MANIFEST.csv') })
    if ($step1Roots.Count -ne 1) { throw '1. adım ZIP kök klasörü doğrulanamadı.' }

    $payloadRoot = Join-Path $work 'BotW-SavageWind-HybridTR-Installer-Payload'
    New-Item -ItemType Directory -Force -Path $payloadRoot | Out-Null
    Copy-Item -Path (Join-Path $step1Roots[0].FullName '*') -Destination $payloadRoot -Recurse -Force
    # Source archives are retained in the Step 01 handoff for provenance only.
    # They must never be embedded into the end-user installer payload.
    $sourceArchives = Join-Path $payloadRoot 'SOURCE-ARCHIVES'
    if (Test-Path $sourceArchives) { Remove-Item $sourceArchives -Recurse -Force }
    $oldManifest = Join-Path $payloadRoot 'PAYLOAD-MANIFEST.csv'
    if (Test-Path $oldManifest) { Remove-Item $oldManifest -Force }

    # Do not redistribute Nintendo game packs. Both language mods are built
    # from the user's own local 1.9.0 Bootup packs during installation.
    $originalModPackDir = Join-Path $payloadRoot 'Payload\Mods\BotW-Turkce-Yama\romfs\Pack'
    if (Test-Path $originalModPackDir) { Remove-Item $originalModPackDir -Recurse -Force }
    $bundledGamePacks = @(Get-ChildItem -LiteralPath $payloadRoot -File -Recurse -Filter 'Bootup_*.pack')
    if ($bundledGamePacks.Count -gt 0) { throw 'Dağıtım payload içinde oyun Bootup paketleri bulundu; kullanıcıya ait oyun dosyaları EXE içine eklenemez.' }
    $nestedArchives = @(Get-ChildItem -LiteralPath $payloadRoot -File -Recurse | Where-Object { $_.Extension -in @('.zip', '.7z', '.rar') })
    if ($nestedArchives.Count -gt 0) { throw 'Dağıtım payload içinde iç içe arşiv bulundu; kaynak veya oyun arşivleri EXE içine eklenemez.' }
    $hybridBuildMarker = Join-Path $payloadRoot 'Payload\Mods\BotW-Hybrid-Localization\BUILD-REQUIRED.txt'
    if (Test-Path $hybridBuildMarker) { Remove-Item $hybridBuildMarker -Force }

    # 3) Retrieve the full original Turkish text sources (not compiled game data).
    $sourceZip = Join-Path $work 'upstream-v1.3.0.zip'
    Write-Host 'Orijinal v1.3.0 Türkçe metin kaynakları alınıyor...' -ForegroundColor Cyan
    Invoke-WebRequest -Uri $sourceArchiveUrl -OutFile $sourceZip -UseBasicParsing -Headers $headers
    $sourceExtract = Join-Path $work 'upstream'
    Expand-Archive -LiteralPath $sourceZip -DestinationPath $sourceExtract -Force
    $originalCandidates = @(Get-ChildItem -LiteralPath $sourceExtract -Directory -Recurse | Where-Object {
        (Test-Path (Join-Path $_.FullName 'ActorType\CookResult.json')) -and
        (Test-Path (Join-Path $_.FullName 'StaticMsg\CookEffect.json')) -and
        (Test-Path (Join-Path $_.FullName 'QuestMsg'))
    })
    if ($originalCandidates.Count -ne 1) { throw 'Orijinal metin kaynak klasörü bulunamadı veya belirsiz.' }
    $originalTextSource = $originalCandidates[0].FullName
    $upstreamLicenses = @(Get-ChildItem -LiteralPath $sourceExtract -File -Filter 'LICENSE' -Recurse)
    if ($upstreamLicenses.Count -ne 1) { throw 'Orijinal projenin lisans dosyası bulunamadı veya belirsiz.' }
    $licenseDir = Join-Path $payloadRoot 'Payload\Licenses'
    New-Item -ItemType Directory -Force -Path $licenseDir | Out-Null
    Copy-Item -LiteralPath $upstreamLicenses[0].FullName -Destination (Join-Path $licenseDir 'ORIGINAL-UPSTREAM-LICENSE.txt') -Force
    $originalJson = @(Get-ChildItem -LiteralPath $originalTextSource -File -Filter '*.json' -Recurse)
    if ($originalJson.Count -ne 1060) { throw "Orijinal Türkçe kaynak JSON sayısı 1060 değil: $($originalJson.Count)" }

    $originalPayloadText = Join-Path $payloadRoot 'Payload\OriginalSource\metin\tr'
    New-Item -ItemType Directory -Force -Path $originalPayloadText | Out-Null
    Copy-Item -Path (Join-Path $originalTextSource '*') -Destination $originalPayloadText -Recurse -Force

    $originalMetadata = Join-Path $payloadRoot 'Payload\OriginalSource\Metadata'
    New-Item -ItemType Directory -Force -Path $originalMetadata | Out-Null
    $originalManifestRows = foreach ($file in Get-ChildItem -LiteralPath $originalPayloadText -File -Filter '*.json' -Recurse) {
        $relative = $file.FullName.Substring($originalPayloadText.Length).TrimStart('\','/').Replace('\','/')
        $json = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($null -eq $json.entries) { throw "Orijinal kaynak JSON entries alanı bulunamadı: $relative" }
        [PSCustomObject]@{
            Path = $relative
            Size = $file.Length
            SHA256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            Commit = $expectedCommit
        }
    }
    $originalManifestRows | Sort-Object Path | Export-Csv -LiteralPath (Join-Path $originalMetadata 'TREE-SHA256.csv') -NoTypeInformation -Encoding UTF8
    $sourceInfo = [PSCustomObject]@{
        source_repository = 'YusufAlisan53/BotW-SavageWind-Turkce'
        source_tag = $tag
        source_commit = $expectedCommit
        source_file_count = $originalJson.Count
        compiled_game_data_included = $false
    }
    $sourceInfo | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $originalMetadata 'SOURCE-INFO.json') -Encoding UTF8

    # 4) Replace the old Step 01 manifest with a manifest for the exact
    # installer payload (fonts + original/hybrid source text + notices only).
    $manifestRows = foreach ($file in Get-ChildItem -LiteralPath $payloadRoot -File -Recurse | Where-Object { $_.Name -ne 'PAYLOAD-MANIFEST.csv' }) {
        $relative = $file.FullName.Substring($payloadRoot.Length).TrimStart('\','/').Replace('\','/')
        [PSCustomObject]@{
            Path = $relative
            Size = $file.Length
            SHA256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
    if (@($manifestRows).Count -lt 2100) { throw 'Kurulum payload manifesti beklenenden az dosya içeriyor.' }
    $manifestRows | Sort-Object Path | Export-Csv -LiteralPath (Join-Path $payloadRoot 'PAYLOAD-MANIFEST.csv') -NoTypeInformation -Encoding UTF8

    $installerPayload = Join-Path $payloadDir 'Installer-Payload.zip'
    if (Test-Path $installerPayload) { Remove-Item $installerPayload -Force }
    Compress-Archive -Path $payloadRoot -DestinationPath $installerPayload -CompressionLevel Optimal
    Write-Host "Kurulum payload'ı hazır: $installerPayload" -ForegroundColor Green

    if ($PreparePayloadOnly) {
        Write-Host "Online Installer payload hazırlığı tamamlandı; Windows EXE derlemesi atlandı." -ForegroundColor Green
        return
    }

    # 5) Fetch and verify the upstream BotwTr compiler binary before embedding.
    $dll = Join-Path $vendor 'BotwTr.dll'
    $expectedGitBlob = 'bc3b4e749bb21cfa165779cdb8895dbeb22c5ba9'
    if (-not (Test-Path $dll)) {
        $raw = "$sourceRawBase/araclar/bin/BotwTr.dll"
        Invoke-WebRequest -Uri $raw -OutFile $dll -UseBasicParsing -Headers $headers
    }
    $bytes = [IO.File]::ReadAllBytes($dll)
    $prefix = [Text.Encoding]::ASCII.GetBytes("blob $($bytes.Length)`0")
    $combined = New-Object byte[] ($prefix.Length + $bytes.Length)
    [Array]::Copy($prefix, 0, $combined, 0, $prefix.Length)
    [Array]::Copy($bytes, 0, $combined, $prefix.Length, $bytes.Length)
    $sha1 = [Security.Cryptography.SHA1]::Create()
    try { $hashBytes = $sha1.ComputeHash($combined) } finally { $sha1.Dispose() }
    $sha = ([BitConverter]::ToString($hashBytes)).Replace('-', '').ToLowerInvariant()
    if ($sha -ne $expectedGitBlob) { Remove-Item $dll -Force; throw "BotwTr derleyicisi doğrulanamadı. Beklenen Git blob: $expectedGitBlob; bulunan: $sha" }

    # 6) Publish a self-contained, single-file Windows GUI installer.
    # `dotnet --list-sdks` can return several SDK versions. Match each output
    # line independently; a plain ^10\. check only examines the first line
    # and incorrectly rejects SDK 10 when an older SDK is listed before it.
    $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    if (-not $dotnet) { $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue }
    if (-not $dotnet) { throw '.NET SDK komutu bulunamadı. .NET 10 SDK kurulumundan sonra dotnet.exe PATH üzerinde görünmüyor.' }

    $sdkOutput = @(& $dotnet.Source --list-sdks 2>&1)
    $sdkExitCode = $LASTEXITCODE
    if ($sdkExitCode -ne 0) {
        $sdkDetails = (($sdkOutput | ForEach-Object { [string]$_ }) -join ' ').Trim()
        throw "dotnet --list-sdks başarısız (exit $sdkExitCode): $sdkDetails"
    }
    $net10Sdks = @(
        $sdkOutput | Where-Object { [regex]::IsMatch([string]$_, '^\s*10\.\d+\.\d+') }
    )
    if ($net10Sdks.Count -eq 0) {
        $installedSdks = (($sdkOutput | ForEach-Object { [string]$_ }) -join '; ').Trim()
        throw ".NET 10 SDK gerekli. Algılanan SDK'lar: $installedSdks. Son kullanıcı uygulaması self-contained olarak yayımlanır."
    }
    Write-Host ("Doğrulanan .NET 10 SDK: {0}" -f ([string]$net10Sdks[0]).Trim()) -ForegroundColor Green
    if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $dist | Out-Null
    Push-Location $app
    try {
        & $dotnet.Source publish '.\BotW.SavageWind.HybridTR.Setup.csproj' -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true "-p:UpdateRepositoryOwner=$UpdateRepositoryOwner" "-p:Version=$appVersion" "-p:InformationalVersion=$appVersion" "-p:AssemblyVersion=$($coreVersion).0" "-p:FileVersion=$($coreVersion).0" -o $dist
        if ($LASTEXITCODE -ne 0) { throw 'dotnet publish başarısız.' }
    }
    finally { Pop-Location }

    $exe = Join-Path $dist 'BotW-SavageWind-HybridTR-Setup.exe'
    if (-not (Test-Path $exe)) { throw 'Beklenen EXE oluşturulmadı.' }
    $hash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    Set-Content -LiteralPath (Join-Path $dist 'SHA256.txt') -Value "$hash  BotW-SavageWind-HybridTR-Setup.exe" -Encoding UTF8
    Write-Host "EXE hazır: $exe" -ForegroundColor Green
    Write-Host "SHA-256: $hash" -ForegroundColor Green
}
finally {
    if (Test-Path $work) { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
}
