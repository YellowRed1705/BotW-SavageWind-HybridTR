param(
    [Parameter(Mandatory=$true)][int]$WaitForPid,
    [Parameter(Mandatory=$true)][string]$TargetExe,
    [Parameter(Mandatory=$true)][string]$StagedExe,
    [Parameter(Mandatory=$true)][ValidatePattern('^[a-fA-F0-9]{64}
    [Parameter(Mandatory=$true)][string]$BackupExe
)
$ErrorActionPreference = 'Stop'
$logPath = Join-Path $env:LOCALAPPDATA 'BotW-SavageWind-HybridTR\updates\apply-update.log'
function Write-UpdateLog([string]$Message) {
    try { Add-Content -LiteralPath $logPath -Value ('[' + (Get-Date -Format 's') + '] ' + $Message) -Encoding UTF8 } catch { }
}
$backupCreated = $false
$targetMoved = $false
try {
    Write-UpdateLog 'Güncelleme uygulayıcısı başladı.'
    try { Wait-Process -Id $WaitForPid -Timeout 180 -ErrorAction Stop } catch {
        if (Get-Process -Id $WaitForPid -ErrorAction SilentlyContinue) { throw 'Uygulama kapanmadı; güncelleme iptal edildi.' }
    }
    if (-not (Test-Path -LiteralPath $TargetExe -PathType Leaf)) { throw 'Mevcut uygulama dosyası bulunamadı.' }
    if (-not (Test-Path -LiteralPath $StagedExe -PathType Leaf)) { throw 'İndirilen güncelleme dosyası bulunamadı.' }
    $actual = (Get-FileHash -LiteralPath $StagedExe -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $ExpectedSha256.ToLowerInvariant()) { throw 'Son SHA-256 kontrolü başarısız.' }

    $backupDir = Split-Path -Parent $BackupExe
    New-Item -ItemType Directory -Force -Path $backupDir | Out-Null
    Copy-Item -LiteralPath $TargetExe -Destination $BackupExe -ErrorAction Stop
    $oldHash = (Get-FileHash -LiteralPath $TargetExe -Algorithm SHA256).Hash
    $copyHash = (Get-FileHash -LiteralPath $BackupExe -Algorithm SHA256).Hash
    if ($oldHash -ne $copyHash) { throw 'Mevcut uygulamanın yedeği doğrulanamadı.' }
    $backupCreated = $true

    $previous = $TargetExe + '.previous-' + [guid]::NewGuid().ToString('N')
    Move-Item -LiteralPath $TargetExe -Destination $previous -ErrorAction Stop
    $targetMoved = $true
    try {
        Move-Item -LiteralPath $StagedExe -Destination $TargetExe -ErrorAction Stop
        $installedHash = (Get-FileHash -LiteralPath $TargetExe -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($installedHash -ne $ExpectedSha256.ToLowerInvariant()) { throw 'Yerine konan uygulama doğrulanamadı.' }
    } catch {
        if (Test-Path -LiteralPath $TargetExe) { Remove-Item -LiteralPath $TargetExe -Force }
        Move-Item -LiteralPath $previous -Destination $TargetExe -ErrorAction Stop
        $targetMoved = $false
        throw
    }
    try { Remove-Item -LiteralPath $previous -Force -ErrorAction SilentlyContinue } catch { }
    Write-UpdateLog 'Yeni uygulama dosyası doğrulandı ve yerleştirildi.'
    Start-Process -FilePath $TargetExe -ArgumentList '--post-update' -WorkingDirectory (Split-Path -Parent $TargetExe)
    Write-UpdateLog 'Yeni sürüm başlatıldı.'
} catch {
    Write-UpdateLog ('HATA: ' + $_.Exception.Message)
    if ($targetMoved -and $backupCreated -and (Test-Path -LiteralPath $BackupExe)) {
        try {
            if (Test-Path -LiteralPath $TargetExe) { Remove-Item -LiteralPath $TargetExe -Force }
            Copy-Item -LiteralPath $BackupExe -Destination $TargetExe -Force
            Write-UpdateLog 'Eski uygulama yedekten geri yüklendi.'
            Start-Process -FilePath $TargetExe -WorkingDirectory (Split-Path -Parent $TargetExe)
        } catch { Write-UpdateLog ('GERİ YÜKLEME HATASI: ' + $_.Exception.Message) }
    }
    elseif ((-not (Get-Process -Id $WaitForPid -ErrorAction SilentlyContinue)) -and (Test-Path -LiteralPath $TargetExe)) {
        # The original app may already have exited even when replacement never
        # began (for example, a missing staged file). Reopen it after failure.
        try {
            Start-Process -FilePath $TargetExe -WorkingDirectory (Split-Path -Parent $TargetExe)
            Write-UpdateLog 'Güncelleme uygulanamadı; mevcut uygulama yeniden başlatıldı.'
        } catch { Write-UpdateLog ('MEVCUT UYGULAMA YENİDEN BAŞLATILAMADI: ' + $_.Exception.Message) }
    }
} finally {
    try { if (Test-Path -LiteralPath $StagedExe) { Remove-Item -LiteralPath $StagedExe -Force } } catch { }
    try { if (Test-Path -LiteralPath $PSCommandPath) { Remove-Item -LiteralPath $PSCommandPath -Force } } catch { }
}
)][string]$ExpectedSha256,
    [Parameter(Mandatory=$true)][string]$BackupExe
)
$ErrorActionPreference = 'Stop'
$logPath = Join-Path $env:LOCALAPPDATA 'BotW-SavageWind-HybridTR\updates\apply-update.log'
function Write-UpdateLog([string]$Message) {
    try { Add-Content -LiteralPath $logPath -Value ('[' + (Get-Date -Format 's') + '] ' + $Message) -Encoding UTF8 } catch { }
}
$backupCreated = $false
$targetMoved = $false
try {
    Write-UpdateLog 'Güncelleme uygulayıcısı başladı.'
    try { Wait-Process -Id $WaitForPid -Timeout 180 -ErrorAction Stop } catch {
        if (Get-Process -Id $WaitForPid -ErrorAction SilentlyContinue) { throw 'Uygulama kapanmadı; güncelleme iptal edildi.' }
    }
    if (-not (Test-Path -LiteralPath $TargetExe -PathType Leaf)) { throw 'Mevcut uygulama dosyası bulunamadı.' }
    if (-not (Test-Path -LiteralPath $StagedExe -PathType Leaf)) { throw 'İndirilen güncelleme dosyası bulunamadı.' }
    $actual = (Get-FileHash -LiteralPath $StagedExe -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $ExpectedSha256.ToLowerInvariant()) { throw 'Son SHA-256 kontrolü başarısız.' }

    $backupDir = Split-Path -Parent $BackupExe
    New-Item -ItemType Directory -Force -Path $backupDir | Out-Null
    Copy-Item -LiteralPath $TargetExe -Destination $BackupExe -ErrorAction Stop
    $oldHash = (Get-FileHash -LiteralPath $TargetExe -Algorithm SHA256).Hash
    $copyHash = (Get-FileHash -LiteralPath $BackupExe -Algorithm SHA256).Hash
    if ($oldHash -ne $copyHash) { throw 'Mevcut uygulamanın yedeği doğrulanamadı.' }
    $backupCreated = $true

    $previous = $TargetExe + '.previous-' + [guid]::NewGuid().ToString('N')
    Move-Item -LiteralPath $TargetExe -Destination $previous -ErrorAction Stop
    $targetMoved = $true
    try {
        Move-Item -LiteralPath $StagedExe -Destination $TargetExe -ErrorAction Stop
        $installedHash = (Get-FileHash -LiteralPath $TargetExe -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($installedHash -ne $ExpectedSha256.ToLowerInvariant()) { throw 'Yerine konan uygulama doğrulanamadı.' }
    } catch {
        if (Test-Path -LiteralPath $TargetExe) { Remove-Item -LiteralPath $TargetExe -Force }
        Move-Item -LiteralPath $previous -Destination $TargetExe -ErrorAction Stop
        $targetMoved = $false
        throw
    }
    try { Remove-Item -LiteralPath $previous -Force -ErrorAction SilentlyContinue } catch { }
    Write-UpdateLog 'Yeni uygulama dosyası doğrulandı ve yerleştirildi.'
    Start-Process -FilePath $TargetExe -ArgumentList '--post-update' -WorkingDirectory (Split-Path -Parent $TargetExe)
    Write-UpdateLog 'Yeni sürüm başlatıldı.'
} catch {
    Write-UpdateLog ('HATA: ' + $_.Exception.Message)
    if ($targetMoved -and $backupCreated -and (Test-Path -LiteralPath $BackupExe)) {
        try {
            if (Test-Path -LiteralPath $TargetExe) { Remove-Item -LiteralPath $TargetExe -Force }
            Copy-Item -LiteralPath $BackupExe -Destination $TargetExe -Force
            Write-UpdateLog 'Eski uygulama yedekten geri yüklendi.'
            Start-Process -FilePath $TargetExe -WorkingDirectory (Split-Path -Parent $TargetExe)
        } catch { Write-UpdateLog ('GERİ YÜKLEME HATASI: ' + $_.Exception.Message) }
    }
} finally {
    try { if (Test-Path -LiteralPath $StagedExe) { Remove-Item -LiteralPath $StagedExe -Force } } catch { }
    try { if (Test-Path -LiteralPath $PSCommandPath) { Remove-Item -LiteralPath $PSCommandPath -Force } } catch { }
}
