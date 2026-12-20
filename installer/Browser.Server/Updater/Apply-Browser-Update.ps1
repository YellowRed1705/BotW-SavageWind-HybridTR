[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][int]$WaitForPid,
    [Parameter(Mandatory=$true)][string]$InstallRoot,
    [string]$StagedZip,
    [string]$ExpectedSha256,
    [string]$VersionTag,
    [switch]$Rollback
)

$ErrorActionPreference = 'Stop'
$InstallRoot = [IO.Path]::GetFullPath($InstallRoot.TrimEnd('\','/'))
$DataRoot = Join-Path $InstallRoot 'Data'
$BackupRoot = Join-Path $DataRoot 'Backups\PreviousVersions'
$LogRoot = Join-Path $env:LOCALAPPDATA 'BotW-SavageWind-HybridTR\Browser\Logs'
$LogPath = Join-Path $LogRoot 'browser-update.log'
New-Item -ItemType Directory -Force -Path $LogRoot | Out-Null

function Write-UpdateLog([string]$Message) {
    try { Add-Content -LiteralPath $LogPath -Value ('[' + (Get-Date -Format 's') + '] ' + $Message) -Encoding UTF8 } catch { }
}
function Wait-ForServer {
    try { Wait-Process -Id $WaitForPid -Timeout 180 -ErrorAction Stop }
    catch {
        if (Get-Process -Id $WaitForPid -ErrorAction SilentlyContinue) {
            throw 'Tarayıcı sunucusu kapanmadı; dosyalar değiştirilmedi.'
        }
    }
}
function Get-AppItems {
    Get-ChildItem -LiteralPath $InstallRoot -Force | Where-Object { $_.Name -ne 'Data' }
}
function Save-AppBackup([string]$Label) {
    New-Item -ItemType Directory -Force -Path $BackupRoot | Out-Null
    $safeLabel = ($Label -replace '[^0-9A-Za-z._-]', '_')
    $backup = Join-Path $BackupRoot ((Get-Date -Format 'yyyyMMdd-HHmmss') + '_' + $safeLabel + '_' + [guid]::NewGuid().ToString('N'))
    $files = Join-Path $backup 'AppFiles'
    New-Item -ItemType Directory -Force -Path $files | Out-Null
    foreach ($item in Get-AppItems) {
        Copy-Item -LiteralPath $item.FullName -Destination $files -Recurse -Force
    }
    if (-not (Test-Path -LiteralPath (Join-Path $files 'HybridTR.Server.exe') -PathType Leaf)) {
        throw 'Önceki uygulama sürümü yedeği doğrulanamadı; güncelleme durduruldu.'
    }
    $manifest = [ordered]@{
        label = $Label
        createdUtc = [DateTime]::UtcNow.ToString('o')
        installRoot = $InstallRoot
    }
    $manifest | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $backup 'backup.json') -Encoding UTF8
    return $backup
}
function Remove-AppFiles {
    foreach ($item in Get-AppItems) {
        Remove-Item -LiteralPath $item.FullName -Recurse -Force
    }
}
function Restore-AppFiles([string]$Backup) {
    $files = Join-Path $Backup 'AppFiles'
    if (-not (Test-Path -LiteralPath $files -PathType Container)) {
        throw 'Uygulama sürümü yedeğinin dosyaları bulunamadı.'
    }
    Remove-AppFiles
    foreach ($item in Get-ChildItem -LiteralPath $files -Force) {
        Copy-Item -LiteralPath $item.FullName -Destination $InstallRoot -Recurse -Force
    }
    if (-not (Test-Path -LiteralPath (Join-Path $InstallRoot 'HybridTR.Server.exe') -PathType Leaf)) {
        throw 'Geri yüklenen sürümde HybridTR.Server.exe bulunamadı.'
    }
}
function Start-NewServer {
    $exe = Join-Path $InstallRoot 'HybridTR.Server.exe'
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) {
        throw 'Yeni uygulama çalıştırılabilir dosyası bulunamadı.'
    }
    Start-Process -FilePath $exe -WorkingDirectory $InstallRoot
}

try {
    if ($InstallRoot -eq [IO.Path]::GetPathRoot($InstallRoot)) {
        throw 'Güvenlik nedeniyle disk kök klasörüne uygulama güncellemesi yapılamaz.'
    }

    Write-UpdateLog 'Güncelleme yardımcı betiği başladı.'
    Wait-ForServer

    if ($Rollback) {
        $latest = Get-ChildItem -LiteralPath $BackupRoot -Directory -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
        if (-not $latest) { throw 'Geri döndürülebilecek önceki sürüm yedeği bulunamadı.' }

        $currentBackup = Save-AppBackup 'rollback-current'
        try {
            Restore-AppFiles $latest.FullName
        }
        catch {
            Write-UpdateLog ('Geri yükleme başarısız; işlem öncesi sürüm geri getiriliyor: ' + $_.Exception.Message)
            Restore-AppFiles $currentBackup
            throw
        }

        Write-UpdateLog ('Önceki sürüm geri yüklendi: ' + $latest.Name)
        Start-NewServer
    }
    else {
        if ([string]::IsNullOrWhiteSpace($StagedZip) -or -not (Test-Path -LiteralPath $StagedZip -PathType Leaf)) {
            throw 'İndirilen güncelleme paketi bulunamadı.'
        }
        if ($ExpectedSha256 -notmatch '^[a-fA-F0-9]{64}$') {
            throw 'Beklenen SHA-256 biçimi geçersiz.'
        }

        $actual = (Get-FileHash -LiteralPath $StagedZip -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actual -ne $ExpectedSha256.ToLowerInvariant()) {
            throw 'Güncelleme paketi son SHA-256 kontrolünü geçemedi.'
        }

        $work = Join-Path $env:TEMP ('HybridTR-Browser-Update-' + [guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Force -Path $work | Out-Null
        try {
            Add-Type -AssemblyName System.IO.Compression.FileSystem
            $zipArchive = [System.IO.Compression.ZipFile]::OpenRead($StagedZip)
            try {
                foreach ($entry in $zipArchive.Entries) {
                    $relative = $entry.FullName.Replace('/', '\')
                    if ([IO.Path]::IsPathRooted($relative) -or $relative.StartsWith('\') -or
                        ($relative -split '\\' | Where-Object { $_ -eq '..' -or $_ -eq '.' }).Count -gt 0) {
                        throw 'Güncelleme arşivinde güvenli olmayan bir dosya yolu bulundu.'
                    }
                    $unixMode = ($entry.ExternalAttributes -shr 16) -band 0xF000
                    if ($unixMode -eq 0xA000) {
                        throw 'Güncelleme arşivinde sembolik bağlantı bulunamaz.'
                    }
                }
            }
            finally { $zipArchive.Dispose() }
            Expand-Archive -LiteralPath $StagedZip -DestinationPath $work -Force
            $newAppRoot = Join-Path $work 'HybridTR'
            if (-not (Test-Path -LiteralPath (Join-Path $newAppRoot 'HybridTR.Server.exe') -PathType Leaf) -or
                -not (Test-Path -LiteralPath (Join-Path $newAppRoot 'wwwroot\index.html') -PathType Leaf)) {
                throw 'Paket yapısı beklenen biçimde değil; gerekli uygulama dosyaları bulunamadı.'
            }

            $backup = Save-AppBackup ($VersionTag + '-previous')
            try {
                Remove-AppFiles
                foreach ($item in Get-ChildItem -LiteralPath $newAppRoot -Force) {
                    Copy-Item -LiteralPath $item.FullName -Destination $InstallRoot -Recurse -Force
                }
                if (-not (Test-Path -LiteralPath (Join-Path $InstallRoot 'HybridTR.Server.exe') -PathType Leaf) -or
                    -not (Test-Path -LiteralPath (Join-Path $InstallRoot 'wwwroot\index.html') -PathType Leaf)) {
                    throw 'Yeni sürüm hedef klasöre yerleştirilemedi.'
                }
            }
            catch {
                Write-UpdateLog ('Yeni sürüm uygulanamadı; önceki dosyalar geri yükleniyor: ' + $_.Exception.Message)
                Restore-AppFiles $backup
                throw
            }
        }
        finally {
            try { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue } catch { }
        }

        Write-UpdateLog ('Yeni sürüm kuruldu: ' + $VersionTag)
        Start-NewServer
    }
}
catch {
    Write-UpdateLog ('HATA: ' + $_.Exception.Message)
    try {
        if (Test-Path -LiteralPath (Join-Path $InstallRoot 'HybridTR.Server.exe')) {
            Start-Process -FilePath (Join-Path $InstallRoot 'HybridTR.Server.exe') -WorkingDirectory $InstallRoot
        }
    } catch {
        Write-UpdateLog ('Uygulama yeniden başlatılamadı: ' + $_.Exception.Message)
    }
}
finally {
    if (-not [string]::IsNullOrWhiteSpace($StagedZip)) {
        try { Remove-Item -LiteralPath $StagedZip -Force -ErrorAction SilentlyContinue } catch { }
    }
    try {
        $scriptRoot = Split-Path -Parent $PSCommandPath
        Start-Sleep -Milliseconds 500
        Remove-Item -LiteralPath $scriptRoot -Recurse -Force -ErrorAction SilentlyContinue
    } catch { }
}
