[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$RepoDir,
    [Parameter(Mandatory=$true)][string]$Version
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$RepoDir = [IO.Path]::GetFullPath($RepoDir)

function Refresh-NodePath {
    $nodePath = Join-Path $env:ProgramFiles 'nodejs'
    if ((Test-Path -LiteralPath $nodePath) -and (($env:PATH -split ';') -notcontains $nodePath)) {
        $env:PATH = "$nodePath;$env:PATH"
    }
}
Refresh-NodePath
$node = Get-Command node.exe -ErrorAction SilentlyContinue
$npm = Get-Command npm.cmd -ErrorAction SilentlyContinue
if (-not $node -or -not $npm) {
    $winget = Get-Command winget.exe -ErrorAction SilentlyContinue
    if (-not $winget) { throw 'Node.js/npm yok ve WinGet bulunamadi. Node.js LTS kurup tekrar deneyin.' }
    Write-Host 'Node.js LTS kuruluyor...'
    & $winget.Source install --id OpenJS.NodeJS.LTS --exact --silent --accept-package-agreements --accept-source-agreements
    if ($LASTEXITCODE -ne 0) { throw "Node.js kurulumu basarisiz (exit $LASTEXITCODE)." }
    Refresh-NodePath
    $node = Get-Command node.exe -ErrorAction SilentlyContinue
    $npm = Get-Command npm.cmd -ErrorAction SilentlyContinue
}
if (-not $node -or -not $npm) { throw 'Node.js veya npm kurulumu sonrasi komutlar bulunamadi.' }
Write-Host ("Node.js hazir: " + (& $node.Source --version))

$uiDir = Join-Path $RepoDir 'installer\BrowserUI'
$serverProject = Join-Path $RepoDir 'installer\Browser.Server\HybridTR.Server.csproj'
$dist = Join-Path $RepoDir 'installer\dist-browser'
$publishDir = Join-Path $dist 'publish'
$packageRoot = Join-Path $dist 'package'
$appRoot = Join-Path $packageRoot 'HybridTR'
if (-not (Test-Path -LiteralPath (Join-Path $uiDir 'package.json'))) { throw 'Browser UI package.json bulunamadi.' }
if (-not (Test-Path -LiteralPath $serverProject)) { throw 'C# browser backend projesi bulunamadi.' }

Write-Host 'Modern tarayici arayuzu derleniyor...'
Push-Location $uiDir
try {
    & $npm.Source install --no-audit --no-fund
    if ($LASTEXITCODE -ne 0) { throw "npm install basarisiz (exit $LASTEXITCODE)." }
    & $npm.Source run build
    if ($LASTEXITCODE -ne 0) { throw "Browser UI derlemesi basarisiz (exit $LASTEXITCODE)." }
}
finally { Pop-Location }

if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null
$versionCore = ($Version -replace '^[vV]', '') -replace '-beta\.\d+$', ''
if ($versionCore -notmatch '^\d+\.\d+\.\d+$') { throw "Browser Beta etiketi beklenen bicimde degil: $Version" }
$browserVersion = ($Version -replace '^[vV]', '') + '-browser.1'
$assemblyVersion = "$versionCore.0"
$dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
if (-not $dotnet) { throw '.NET 10 SDK bulunamadi; browser backend yayimlanamadi.' }

Write-Host 'C# yerel browser backend yayinlaniyor...'
& $dotnet.Source publish $serverProject --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false "-p:Version=$versionCore" "-p:InformationalVersion=$browserVersion" "-p:AssemblyVersion=$assemblyVersion" "-p:FileVersion=$assemblyVersion" --output $publishDir
if ($LASTEXITCODE -ne 0) { throw "Browser backend publish basarisiz (exit $LASTEXITCODE)." }

New-Item -ItemType Directory -Force -Path $appRoot | Out-Null
Copy-Item -Path (Join-Path $publishDir '*') -Destination $appRoot -Recurse -Force
$launchers = @(Get-ChildItem -LiteralPath $RepoDir -File -Filter '00*.bat')
if ($launchers.Count -ne 1) { throw 'Beklenen tek ana BAT baslaticisi bulunamadi.' }
Copy-Item -LiteralPath $launchers[0].FullName -Destination $packageRoot
Copy-Item -LiteralPath (Join-Path $RepoDir 'installer\README_BROWSER_TR.txt') -Destination (Join-Path $appRoot 'README_TR.txt')
$versionInfo = [ordered]@{
    version = $browserVersion
    releaseTag = $Version
    channel = 'beta'
    updatedUtc = [DateTime]::UtcNow.ToString('o')
}
$versionInfo | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $appRoot 'Version.json') -Encoding UTF8

if (-not (Test-Path -LiteralPath (Join-Path $appRoot 'HybridTR.Server.exe') -PathType Leaf)) { throw 'Browser server EXE publish cikisinda bulunamadi.' }
if (-not (Test-Path -LiteralPath (Join-Path $appRoot 'wwwroot\index.html') -PathType Leaf)) { throw 'Browser arayuzu publish cikisinda bulunamadi.' }
if (-not (Test-Path -LiteralPath (Join-Path $appRoot 'wwwroot\hybrid-banner.webp') -PathType Leaf)) { throw 'HybridTR header banner publish cikisinda bulunamadi.' }
if (-not (Test-Path -LiteralPath (Join-Path $appRoot 'Updater\Apply-Browser-Update.ps1') -PathType Leaf)) { throw 'Self-update yardimci betigi publish cikisinda bulunamadi.' }

$rootItems = @(Get-ChildItem -LiteralPath $packageRoot -Force)
$rootBatch = @($rootItems | Where-Object { -not $_.PSIsContainer -and $_.Extension -ieq '.bat' })
$rootApp = @($rootItems | Where-Object { $_.PSIsContainer -and $_.Name -eq 'HybridTR' })
if ($rootItems.Count -ne 2 -or $rootBatch.Count -ne 1 -or $rootApp.Count -ne 1) {
    throw 'Tarayici paketinin kokunde yalnizca ana BAT ve HybridTR klasoru bulunmali.'
}

$browserZip = Join-Path $dist 'BotW-SavageWind-HybridTR-Browser.zip'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($browserZip, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in Get-ChildItem -LiteralPath $packageRoot -File -Recurse) {
        $relative = $file.FullName.Substring($packageRoot.Length).TrimStart([char[]]@('\', '/')).Replace('\', '/')
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, $file.FullName, $relative, [System.IO.Compression.CompressionLevel]::Optimal
        ) | Out-Null
    }
}
finally { $archive.Dispose() }

$verifyRoot = Join-Path $dist 'verify-extraction'
if (Test-Path -LiteralPath $verifyRoot) { Remove-Item -LiteralPath $verifyRoot -Recurse -Force }
Expand-Archive -LiteralPath $browserZip -DestinationPath $verifyRoot -Force
$verifiedItems = @(Get-ChildItem -LiteralPath $verifyRoot -Force)
$verifiedBats = @($verifiedItems | Where-Object { -not $_.PSIsContainer -and $_.Name -like '00*.bat' })
$verifiedApp = @($verifiedItems | Where-Object { $_.PSIsContainer -and $_.Name -eq 'HybridTR' })
$verifiedAppRoot = Join-Path $verifyRoot 'HybridTR'
if ($verifiedItems.Count -ne 2 -or $verifiedBats.Count -ne 1 -or $verifiedApp.Count -ne 1 -or
    -not (Test-Path -LiteralPath (Join-Path $verifiedAppRoot 'HybridTR.Server.exe') -PathType Leaf) -or
    -not (Test-Path -LiteralPath (Join-Path (Join-Path $verifiedAppRoot 'wwwroot') 'index.html') -PathType Leaf)) {
    throw 'ZIP extraction did not produce the expected BAT + HybridTR root layout.'
}
Remove-Item -LiteralPath $verifyRoot -Recurse -Force
$browserHash = (Get-FileHash -LiteralPath $browserZip -Algorithm SHA256).Hash.ToLowerInvariant()
$hashFile = Join-Path $RepoDir 'installer\dist\SHA256.txt'
if (-not (Test-Path -LiteralPath $hashFile)) { throw 'EXE SHA256 dosyasi browser paketi olusturulmadan once bulunamadi.' }
$browserHashLine = ("{0}  {1}" -f $browserHash, 'BotW-SavageWind-HybridTR-Browser.zip')
$existingHashText = [IO.File]::ReadAllText($hashFile)
$separator = if ($existingHashText.Length -gt 0 -and ([int][char]$existingHashText[$existingHashText.Length - 1]) -notin @(10,13)) { [Environment]::NewLine } else { '' }
[IO.File]::AppendAllText($hashFile, $separator + $browserHashLine + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
Write-Host ("Browser ZIP: " + $browserZip)
Write-Host ("Browser ZIP SHA-256: " + $browserHash)
