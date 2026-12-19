[CmdletBinding()]
param(
    [ValidateSet('Initialize','Release','All')]
    [string]$Mode = 'Initialize',
    [string]$Version = 'v0.1.0-beta.6'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# BotW-SavageWind-HybridTR publisher
# No tokens are collected or written by this script. GitHub CLI handles sign-in.
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$configPath = Join-Path $scriptRoot 'publish-config.json'
if (-not (Test-Path -LiteralPath $configPath)) { throw "Yayin ayar dosyasi bulunamadi: $configPath" }
$config = Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json
$overlayRoot = Join-Path $scriptRoot 'RepositoryOverlay'
$script:IsRepoMode = $false
if (-not (Test-Path -LiteralPath $overlayRoot)) {
    # The same publisher is copied into the repository at tools/publisher.
    # When launched there, operate on that clean checkout instead of recloning it.
    $repoRootCandidate = [IO.Path]::GetFullPath((Join-Path $scriptRoot '..\..'))
    if (Test-Path -LiteralPath (Join-Path $repoRootCandidate '.git')) {
        $script:IsRepoMode = $true
        $overlayRoot = $repoRootCandidate
    } else {
        throw "RepositoryOverlay klasoru bulunamadi: $overlayRoot"
    }
}

$sourceRepo = [string]$config.sourceRepository
$repoName = [string]$config.repositoryName
$description = [string]$config.repositoryDescription
$projectTitle = [string]$config.projectTitle
if ($script:IsRepoMode) {
    $workspaceRoot = Split-Path -Parent (Split-Path -Parent $scriptRoot)
    $repoPath = $workspaceRoot
} else {
    $workspaceRoot = Join-Path $env:LOCALAPPDATA ([string]$config.workspaceRelativePath)
    $repoPath = Join-Path $workspaceRoot 'repository'
}
$tag = $Version

function Write-Step([string]$Message) { Write-Host "`n==> $Message" -ForegroundColor Cyan }
function Write-Ok([string]$Message) { Write-Host "[OK] $Message" -ForegroundColor Green }
function Write-Warn([string]$Message) { Write-Host "[!] $Message" -ForegroundColor Yellow }
function Fail([string]$Message) { throw $Message }

function Refresh-Path {
    $parts = @($env:PATH -split ';' | Where-Object { $_ })
    $known = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\Git\cmd'),
        (Join-Path $env:ProgramFiles 'Git\cmd'),
        (Join-Path $env:ProgramFiles 'GitHub CLI'),
        (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Links'),
        (Join-Path $env:ProgramFiles 'dotnet'),
        (Join-Path $env:ProgramFiles 'nodejs')
    )
    foreach ($p in $known) { if ((Test-Path -LiteralPath $p) -and ($parts -notcontains $p)) { $parts += $p } }
    $env:PATH = ($parts -join ';')
}

function Invoke-Native {
    param([Parameter(Mandatory=$true)][string]$File, [Parameter(Mandatory=$true)][string[]]$CliArgs, [switch]$AllowFailure)
    & $File @CliArgs
    $code = $LASTEXITCODE
    if (($code -ne 0) -and -not $AllowFailure) { Fail "Komut basarisiz (exit $code): $File $($CliArgs -join ' ')" }
    return $code
}

function Invoke-NativeCapture {
    param([Parameter(Mandatory=$true)][string]$File, [Parameter(Mandatory=$true)][string[]]$CliArgs)
    $previousPreference = $ErrorActionPreference
    $captured = @()
    $code = 1
    try {
        # GitHub CLI uses a non-zero exit code for an absent Release. Capture
        # stderr without allowing the script's global Stop preference to abort.
        $ErrorActionPreference = 'Continue'
        $captured = @(& $File @CliArgs 2>&1)
        $code = $LASTEXITCODE
    }
    catch {
        $captured = @($_.Exception.Message)
        if ($null -ne $LASTEXITCODE) { $code = $LASTEXITCODE }
    }
    finally {
        $ErrorActionPreference = $previousPreference
    }
    return [pscustomobject]@{ ExitCode = [int]$code; Output = @($captured) }
}

function Test-RemoteReleaseExists([string]$Gh, [string]$Target, [string]$Version) {
    # List the complete release collection. Unlike `gh release view <tag>`,
    # an empty result is a normal success and cannot throw on stderr under
    # $ErrorActionPreference = Stop.
    $query = Invoke-NativeCapture -File $Gh -CliArgs @('api','--paginate',"repos/$Target/releases?per_page=100",'--jq','.[].tag_name')
    if ($query.ExitCode -ne 0) {
        $detail = (($query.Output | ForEach-Object { [string]$_ }) -join ' ').Trim()
        Fail "GitHub Release listesi okunamadi (exit $($query.ExitCode)): $detail"
    }
    foreach ($entry in @($query.Output)) {
        if (([string]$entry).Trim() -ceq $Version) { return $true }
    }
    return $false
}

function Install-WinGetPackage([string]$Id) {
    $winget = Get-Command winget.exe -ErrorAction SilentlyContinue
    if (-not $winget) { Fail 'WinGet bulunamadi. Windows App Installer (WinGet) yuklu olmali. Herhangi bir degisiklik yapilmadi.' }
    Write-Step "$Id kuruluyor (WinGet)"
    Invoke-Native -File $winget.Source -CliArgs @('install','--id',$Id,'--exact','--silent','--accept-package-agreements','--accept-source-agreements') | Out-Null
    Refresh-Path
}

function Ensure-Git {
    Refresh-Path
    if (-not (Get-Command git.exe -ErrorAction SilentlyContinue)) { Install-WinGetPackage 'Git.Git' }
    $git = Get-Command git.exe -ErrorAction SilentlyContinue
    if (-not $git) { Fail 'Git kurulumu sonrasi git.exe bulunamadi. Bilgisayari yeniden baslatip tekrar deneyin.' }
    Write-Ok "Git bulundu: $(& $git.Source --version)"
}

function Ensure-Gh {
    Refresh-Path
    if (-not (Get-Command gh.exe -ErrorAction SilentlyContinue)) { Install-WinGetPackage 'GitHub.cli' }
    $gh = Get-Command gh.exe -ErrorAction SilentlyContinue
    if (-not $gh) { Fail 'GitHub CLI kurulumu sonrasi gh.exe bulunamadi. Bilgisayari yeniden baslatip tekrar deneyin.' }
    Write-Ok "GitHub CLI bulundu: $(& $gh.Source --version)"
    return $gh.Source
}

function Ensure-DotNet10 {
    Refresh-Path
    $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    $has10 = $false
    if ($dotnet) {
        $sdks = & $dotnet.Source --list-sdks 2>$null
        $has10 = (($sdks -join "`n") -match '(?m)^10\.')
    }
    if (-not $has10) {
        Write-Warn '.NET 10 SDK bulunamadi. Kurulum araci build icin Microsoft .NET 10 SDK kuracak.'
        Install-WinGetPackage 'Microsoft.DotNet.SDK.10'
        Refresh-Path
        $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
        if (-not $dotnet) { Fail '.NET 10 SDK kuruldu ancak dotnet.exe bulunamadi. Oturumu kapatip tekrar deneyin.' }
        $sdks = & $dotnet.Source --list-sdks 2>$null
        if (($sdks -join "`n") -notmatch '(?m)^10\.') { Fail '.NET 10 SDK dogrulanamadi.' }
    }
    Write-Ok '.NET 10 SDK hazir.'
}

function Ensure-GitHubSignIn([string]$Gh) {
    Write-Step 'GitHub hesabi kontrol ediliyor'
    # Keep the GitHub CLI session persistent. Do not run `gh auth refresh`
    # on every launch: refresh can reopen the device-login flow every time.
    & $Gh auth status --hostname github.com *> $null
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'Ilk kullanimda tarayici acilacak. GitHub hesabina giris yapip izin vermen yeterli; sonraki calistirmalarda kayitli oturum kullanilir.' -ForegroundColor Yellow
        Invoke-Native -File $Gh -CliArgs @('auth','login','--hostname','github.com','--git-protocol','https','--web','--scopes','repo') | Out-Null
    }
    Invoke-Native -File $Gh -CliArgs @('auth','status','--hostname','github.com') | Out-Null
    # Configures git to use the credential store managed by gh; this does not
    # initiate a browser login when a valid session already exists.
    Invoke-Native -File $Gh -CliArgs @('auth','setup-git') | Out-Null
    $login = (& $Gh api user --jq '.login' 2>$null | Select-Object -First 1)
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($login)) { Fail 'GitHub kullanicisi dogrulanamadi.' }
    Write-Ok "GitHub hesabi: $login"
    return [string]$login
}

function Get-GitHubRepo([string]$Gh, [string]$FullName) {
    # List repositories using a FIXED jq expression, then compare names in
    # PowerShell. Do not inject repository names into a jq program: hyphens in
    # names such as BotW-SavageWind-HybridTR can be parsed as jq subtraction
    # operators when native argument quoting differs between PowerShell hosts.
    # Listing also makes an absent fork a normal empty result (not an HTTP 404).
    $slash = $FullName.IndexOf('/')
    if ($slash -le 0 -or $slash -ge ($FullName.Length - 1) -or $FullName.IndexOf('/', $slash + 1) -ge 0) {
        Fail "Gecersiz GitHub depo adi: $FullName"
    }
    $ownerName = $FullName.Substring(0, $slash)
    $targetName = $FullName.Substring($slash + 1)

    try {
        # --paginate applies this constant filter to each page. Output is a
        # simple list of full names; no dynamic expression or embedded quotes.
        $repoNames = @(& $Gh api 'user/repos?per_page=100&affiliation=owner' --paginate --jq '.[].full_name' 2>&1)
        $listExitCode = $LASTEXITCODE
    }
    catch {
        Fail "GitHub depo listesi okunamadi ($FullName): $($_.Exception.Message)"
    }
    if ($listExitCode -ne 0) {
        $detail = (($repoNames | ForEach-Object { [string]$_ }) -join ' ').Trim()
        Fail "GitHub depo listesi sorgusu basarisiz (exit $listExitCode): $detail"
    }

    $found = $false
    foreach ($entry in $repoNames) {
        $candidate = ([string]$entry).Trim()
        if ($candidate.Equals($FullName, [StringComparison]::OrdinalIgnoreCase)) {
            $found = $true
            break
        }
    }
    if (-not $found) { return $null }

    # The exact repository exists. Fetch its metadata as JSON and parse it
    # locally; this avoids jq quoting issues and preserves fork/parent fields.
    try {
        $details = @(& $Gh api ("repos/{0}/{1}" -f $ownerName, $targetName) 2>&1)
        $detailExitCode = $LASTEXITCODE
    }
    catch {
        Fail "GitHub depo bilgisi okunamadi ($FullName): $($_.Exception.Message)"
    }
    if ($detailExitCode -ne 0) {
        $detail = (($details | ForEach-Object { [string]$_ }) -join ' ').Trim()
        Fail "GitHub depo bilgisi sorgusu basarisiz (exit $detailExitCode): $detail"
    }
    $detailsJson = (($details | ForEach-Object { [string]$_ }) -join "`n")
    try {
        $repo = $detailsJson | ConvertFrom-Json
    }
    catch {
        Fail "GitHub depo bilgisi JSON olarak okunamadi: $FullName"
    }
    if ([string]$repo.full_name -ine $FullName) {
        Fail "GitHub beklenmeyen depo dondurdu. Beklenen: $FullName; gelen: $($repo.full_name)"
    }
    return $repo
}
function Ensure-Fork([string]$Gh, [string]$Owner) {
    $target = "$Owner/$repoName"
    Write-Step "Hedef repository kontrol ediliyor: $target"
    $existing = Get-GitHubRepo -Gh $Gh -FullName $target
    if ($null -ne $existing) {
        if (-not $existing.fork -or $existing.parent.full_name -ne $sourceRepo) {
            Fail "$target zaten var ancak beklenen kaynak deponun fork'u degil. Guvenlik icin hicbir dosyaya dokunulmayacak."
        }
        Write-Ok "Mevcut dogru fork kullanilacak: $target"
        return $target
    }

    Write-Step "Gercek fork olusturuluyor: $target"
    Invoke-Native -File $Gh -CliArgs @('repo','fork',$sourceRepo,'--fork-name',$repoName,'--clone=false') | Out-Null
    for ($i=0; $i -lt 30; $i++) {
        Start-Sleep -Seconds 3
        $created = Get-GitHubRepo -Gh $Gh -FullName $target
        if ($null -ne $created) {
            if (-not $created.fork -or $created.parent.full_name -ne $sourceRepo) { Fail 'Olusturulan depo beklenen kaynak fork olarak dogrulanamadi.' }
            Write-Ok "Fork dogrulandi: https://github.com/$target"
            return $target
        }
    }
    Fail 'Fork GitHub uzerinde olusturuldu ancak API dogrulamasi zamaninda tamamlanmadi. Tekrar calistirdiginda mevcut fork kontrol edilecek.'
}

function Normalize-GitRemote([string]$Url) {
    if ([string]::IsNullOrWhiteSpace($Url)) { return '' }
    $value = $Url.Trim()
    $value = $value -replace '^git@github\.com:', 'https://github.com/'
    $value = $value -replace '\.git$', ''
    return $value.TrimEnd('/').ToLowerInvariant()
}

function Ensure-RepositoryClone([string]$Gh, [string]$Target, [string]$Owner) {
    New-Item -ItemType Directory -Force -Path $workspaceRoot | Out-Null
    $git = (Get-Command git.exe -ErrorAction Stop).Source

    if (-not (Test-Path -LiteralPath (Join-Path $repoPath '.git'))) {
        if (Test-Path -LiteralPath $repoPath) {
            $suffix = Get-Date -Format 'yyyyMMdd-HHmmss'
            $script:repoPath = Join-Path $workspaceRoot "repository-$suffix"
        }
        Write-Step 'Mevcut fork dogrudan GitHub adresinden klonlaniyor'
        # Clone the exact target fork. `gh repo clone` may configure remotes
        # differently for a fork depending on gh settings/version.
        Invoke-Native -File $git -CliArgs @('clone','--origin','origin',"https://github.com/$Target.git",$script:repoPath) | Out-Null
    }

    # Preserve unknown local edits. Only .NET's disposable build outputs are
    # tolerated here because a previous failed build can leave App/bin and
    # App/obj behind. These folders are never staged as source and are added to
    # installer/.gitignore by the overlay below.
    $status = @(& $git -C $script:repoPath status --porcelain --untracked-files=all)
    if ($LASTEXITCODE -ne 0) { Fail 'Git calisma durumu okunamadi.' }
    $unexpectedStatus = @()
    foreach ($statusLine in $status) {
        $entry = [string]$statusLine
        if ($entry.Length -lt 4) { $unexpectedStatus += $entry; continue }
        $changedPath = $entry.Substring(3).Trim().Trim('"').Replace('\','/')
        if ($changedPath -match '^installer/App/(bin|obj)/') { continue }
        $unexpectedStatus += $entry
    }
    if ($unexpectedStatus.Count -gt 0) {
        $details = ($unexpectedStatus | Select-Object -First 8) -join '; '
        Fail "Yerel fork klasorunde baska kaydedilmemis degisiklikler var. Dosyalara dokunulmayacak. Once bunlari incele veya commit et: $details | Klasor: $script:repoPath"
    }
    if ($status.Count -gt 0) {
        Write-Warn 'Onceki .NET derlemesinden kalan App/bin ve App/obj ciktilari korundu; bu klasorler kaynak commitine eklenmeyecek.'
    }

    $expectedOrigin = Normalize-GitRemote "https://github.com/$Target.git"
    $expectedUpstream = Normalize-GitRemote "https://github.com/$sourceRepo.git"
    $targetOriginUrl = "https://github.com/$Target.git"
    $sourceUpstreamUrl = "https://github.com/$sourceRepo.git"

    # Do not infer remote existence from LASTEXITCODE after a piped command.
    # Read the remote-name list first; this is reliable even when PowerShell
    # pipeline/native-command exit handling differs between Windows versions.
    $remoteNamesOutput = & $git -C $script:repoPath remote 2>$null
    $remoteNamesExit = $LASTEXITCODE
    if ($remoteNamesExit -ne 0) { Fail 'Git remote listesi okunamadi.' }
    $remoteNames = @($remoteNamesOutput | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })

    if ($remoteNames -notcontains 'origin') {
        Invoke-Native -File $git -CliArgs @('-C',$script:repoPath,'remote','add','origin',$targetOriginUrl) | Out-Null
        Write-Ok 'origin beklenen fork olarak eklendi.'
    } else {
        $originUrlsOutput = & $git -C $script:repoPath remote get-url --all origin 2>$null
        $originUrlsExit = $LASTEXITCODE
        if ($originUrlsExit -ne 0) { Fail "origin remotu mevcut ancak URL okunamadi. Dosyalar korunarak durduruldu: $script:repoPath" }
        $originUrls = @($originUrlsOutput | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
        $originNorms = @($originUrls | ForEach-Object { Normalize-GitRemote $_ })
        if (($originNorms.Count -eq 1) -and ($originNorms[0] -eq $expectedOrigin)) {
            Write-Ok 'Mevcut origin zaten hedef fork adresini kullaniyor.'
        } elseif (($originNorms.Count -eq 1) -and ($originNorms[0] -eq $expectedUpstream)) {
            Invoke-Native -File $git -CliArgs @('-C',$script:repoPath,'remote','set-url','origin',$targetOriginUrl) | Out-Null
            Write-Ok 'origin kaynak depodan hedef fork adresine duzeltildi.'
        } else {
            $seenOrigin = ($originUrls -join ', ')
            Fail "Yerel origin beklenen fork veya bilinen kaynak depo degil (veya birden fazla URL iceriyor): $seenOrigin. Dosyalar korunarak durduruldu."
        }
    }

    if ($remoteNames -notcontains 'upstream') {
        Invoke-Native -File $git -CliArgs @('-C',$script:repoPath,'remote','add','upstream',$sourceUpstreamUrl) | Out-Null
        Write-Ok 'upstream kaynak deposu eklendi.'
    } else {
        $upstreamUrlsOutput = & $git -C $script:repoPath remote get-url --all upstream 2>$null
        $upstreamUrlsExit = $LASTEXITCODE
        if ($upstreamUrlsExit -ne 0) { Fail 'upstream remotu mevcut ancak URL okunamadi. Dosyalar korunarak durduruldu.' }
        $upstreamUrls = @($upstreamUrlsOutput | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
        $upstreamNorms = @($upstreamUrls | ForEach-Object { Normalize-GitRemote $_ })
        if (($upstreamNorms.Count -eq 1) -and ($upstreamNorms[0] -eq $expectedUpstream)) {
            Write-Ok 'Mevcut upstream zaten kaynak depo adresini kullaniyor.'
        } elseif (($upstreamNorms.Count -eq 1) -and ($upstreamNorms[0] -eq $expectedOrigin)) {
            Invoke-Native -File $git -CliArgs @('-C',$script:repoPath,'remote','set-url','upstream',$sourceUpstreamUrl) | Out-Null
            Write-Ok 'upstream hedef fork adresinden kaynak depo adresine duzeltildi.'
        } else {
            $seenUpstream = ($upstreamUrls -join ', ')
            Fail "Yerel upstream kaynak depo ile eslesmiyor (veya birden fazla URL iceriyor): $seenUpstream. Dosyalar korunarak durduruldu."
        }
    }

    # Verify both fetch and push destinations. A custom pushurl must not send
    # project commits to an unexpected repository.
    $finalOriginUrls = @(& $git -C $script:repoPath remote get-url --all origin 2>$null)
    if ($LASTEXITCODE -ne 0) { Fail 'origin son dogrulamasi basarisiz.' }
    $finalOriginPushUrls = @(& $git -C $script:repoPath remote get-url --push --all origin 2>$null)
    if ($LASTEXITCODE -ne 0) { Fail 'origin push adresi dogrulanamadi.' }
    $finalUpstreamUrls = @(& $git -C $script:repoPath remote get-url --all upstream 2>$null)
    if ($LASTEXITCODE -ne 0) { Fail 'upstream son dogrulamasi basarisiz.' }

    $finalOriginNorms = @($finalOriginUrls | ForEach-Object { Normalize-GitRemote ([string]$_) })
    $finalOriginPushNorms = @($finalOriginPushUrls | ForEach-Object { Normalize-GitRemote ([string]$_) })
    $finalUpstreamNorms = @($finalUpstreamUrls | ForEach-Object { Normalize-GitRemote ([string]$_) })
    if (($finalOriginNorms.Count -ne 1) -or ($finalOriginNorms[0] -ne $expectedOrigin)) { Fail "origin dogrulanamadi. Beklenen: $expectedOrigin; gelen: $($finalOriginNorms -join ', ')" }
    if (($finalOriginPushNorms.Count -ne 1) -or ($finalOriginPushNorms[0] -ne $expectedOrigin)) { Fail "origin push adresi beklenen fork degil: $($finalOriginPushNorms -join ', ')" }
    if (($finalUpstreamNorms.Count -ne 1) -or ($finalUpstreamNorms[0] -ne $expectedUpstream)) { Fail "upstream dogrulanamadi. Beklenen: $expectedUpstream; gelen: $($finalUpstreamNorms -join ', ')" }
    Write-Ok "origin: $Target"
    Write-Ok "upstream: $sourceRepo"

    $repoInfo = Get-GitHubRepo -Gh $Gh -FullName $Target
    if ($null -eq $repoInfo) { Fail 'Fork bilgisi GitHub API uzerinden okunamadi.' }
    if (-not $repoInfo.fork -or $repoInfo.parent.full_name -ne $sourceRepo) { Fail "GitHub hedef deposu beklenen kaynagin fork'u degil." }
    $branch = [string]$repoInfo.default_branch
    Invoke-Native -File $git -CliArgs @('-C',$script:repoPath,'checkout',$branch) | Out-Null
    Invoke-Native -File $git -CliArgs @('-C',$script:repoPath,'pull','--ff-only','origin',$branch) | Out-Null
    return $script:repoPath
}

function Test-InstallerPayloadSafety([string]$Root) {
    $installerRoot = Join-Path $Root 'installer'
    $payloadZip = Join-Path $installerRoot 'Payload\STEP01-Dual-Mod-Source-Payload.zip'
    if (-not (Test-Path -LiteralPath $payloadZip)) { Fail "Guvenli Step01 payload bulunamadi: $payloadZip" }

    $loosePacks = @(Get-ChildItem -LiteralPath $installerRoot -File -Recurse -ErrorAction Stop | Where-Object { $_.Name -match '^(?i:Bootup_).+\.pack$' })
    if ($loosePacks.Count -gt 0) { Fail 'Installer kaynaklarinda Bootup oyun paketi bulundu. GitHub islemleri baslatilmadi.' }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::OpenRead($payloadZip)
    try {
        $unsafe = @($archive.Entries | Where-Object {
            $_.FullName -match '(?i)(^|/)(SOURCE-ARCHIVES)(/|$)|\.(pack|zip|7z|rar)$'
        })
        if ($unsafe.Count -gt 0) {
            $sample = ($unsafe | Select-Object -First 5 | ForEach-Object { $_.FullName }) -join ', '
            Fail "Dagitim payload icinde oyun paketi veya ic ice kaynak arsivi bulundu: $sample. Fork/release islemi baslatilmadi."
        }
        $hybridJson = @($archive.Entries | Where-Object { $_.FullName -match '(?i)Payload/HybridSource/metin/tr/.+\.json$' })
        if ($hybridJson.Count -ne 1060) { Fail "Hibrit kaynak JSON sayisi 1060 degil: $($hybridJson.Count). Fork/release islemi baslatilmadi." }
    }
    finally { $archive.Dispose() }
    Write-Ok 'Yayin oncesi payload guvenlik kontrolu gecti: Bootup oyun dosyasi ve ic ice kaynak arsivi yok.'
}

function Copy-OverlayTree([string]$Source, [string]$Destination) {
    New-Item -ItemType Directory -Force -Path $Destination | Out-Null
    foreach ($child in Get-ChildItem -LiteralPath $Source -Force) {
        $target = Join-Path $Destination $child.Name
        if ($child.PSIsContainer) {
            Copy-OverlayTree -Source $child.FullName -Destination $target
        } else {
            Copy-Item -LiteralPath $child.FullName -Destination $target -Force
        }
    }
}

function Copy-RepositoryOverlay([string]$Destination) {
    if ($script:IsRepoMode) { Write-Ok 'Yayinci zaten fork deposunun icinde calisiyor; overlay kopyasi gerekmiyor.'; return }
    Write-Step 'Proje dosyalari fork deposuna aktariliyor'
    Copy-OverlayTree -Source $overlayRoot -Destination $Destination
    Write-Ok 'README, installer kaynaklari, publisher ve Issue sablonu kopyalandi.'
}

function Commit-And-Push([string]$Gh, [string]$Target, [string]$Owner, [string]$RepoDir) {
    $git = (Get-Command git.exe -ErrorAction Stop).Source
    $loginData = & $Gh api user 2>$null | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0) { Fail 'GitHub profil bilgisi alinamadi.' }
    $displayName = if ($loginData.name) { [string]$loginData.name } else { $Owner }
    $email = if ($loginData.email) { [string]$loginData.email } else { "$($loginData.id)+$Owner@users.noreply.github.com" }
    Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'config','user.name',$displayName) | Out-Null
    Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'config','user.email',$email) | Out-Null

    Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'add','--','README.md','PROJECT-INFO.json','kurulum.bat','ceviri_raporu.md','installer','tools/publisher','.github/ISSUE_TEMPLATE','.github/workflows','docs') | Out-Null
    & $git -C $RepoDir diff --cached --quiet
    $diffCode = $LASTEXITCODE
    if ($diffCode -eq 1) {
        Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'commit','-m','Prepare BotW SavageWind HybridTR project and publisher') | Out-Null
        Write-Ok 'Proje kaynaklari icin commit hazirlandi.'
    } elseif ($diffCode -eq 0) {
        Write-Ok 'Fork deposu zaten guncel; yeni commit gerekmiyor.'
    } else { Fail 'Git staged diff kontrolu basarisiz.' }

    # Push even when a previous attempt committed locally but lost network before push.
    Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'push','origin','HEAD') | Out-Null
    Write-Ok 'Kaynaklar fork deposuna gonderildi.'

    $patch = @{
        description = $description
        has_issues = $true
        has_wiki = $false
    }
    $json = $patch | ConvertTo-Json -Compress
    $null = $json | & $Gh api "repos/$Target" --method PATCH --input -
    if ($LASTEXITCODE -ne 0) { Write-Warn 'Repository aciklamasi/ayarlar otomatik guncellenemedi; kaynak commit islemi tamamlandi.' }
    Write-Ok "Repository hazir: https://github.com/$Target"
}


function Ensure-Node {
    Refresh-Path
    $node = Get-Command node.exe -ErrorAction SilentlyContinue
    $npm = Get-Command npm.cmd -ErrorAction SilentlyContinue
    if (-not $node -or -not $npm) {
        Write-Warn 'Node.js/npm bulunamadi. Tarayici arayuzunu derlemek icin Node.js LTS kurulacak.'
        Install-WinGetPackage 'OpenJS.NodeJS.LTS'
        Refresh-Path
        $node = Get-Command node.exe -ErrorAction SilentlyContinue
        $npm = Get-Command npm.cmd -ErrorAction SilentlyContinue
    }
    if (-not $node -or -not $npm) { Fail 'Node.js veya npm bulunamadi. Tarayici paketi derlenemedi.' }
    Write-Ok "Node.js hazir: $(& $node.Source --version)"
    return $npm.Source
}

function Build-BrowserPackage([string]$RepoDir, [string]$Version) {
    $npm = Ensure-Node
    $uiDir = Join-Path $RepoDir 'installer\BrowserUI'
    $serverProject = Join-Path $RepoDir 'installer\Browser.Server\HybridTR.Server.csproj'
    $dist = Join-Path $RepoDir 'installer\dist-browser'
    $publishDir = Join-Path $dist 'publish'
    $packageRoot = Join-Path $dist 'package'
    $appRoot = Join-Path $packageRoot 'HybridTR'

    if (-not (Test-Path -LiteralPath (Join-Path $uiDir 'package.json'))) { Fail 'Browser UI package.json bulunamadi.' }
    if (-not (Test-Path -LiteralPath $serverProject)) { Fail 'C# browser backend projesi bulunamadi.' }

    Write-Step 'Modern tarayici arayuzu derleniyor'
    Push-Location $uiDir
    try {
        & $npm install --no-audit --no-fund
        if ($LASTEXITCODE -ne 0) { Fail "npm install basarisiz (exit $LASTEXITCODE)." }
        & $npm run build
        if ($LASTEXITCODE -ne 0) { Fail "Browser UI derlemesi basarisiz (exit $LASTEXITCODE)." }
    }
    finally { Pop-Location }

    if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

    $versionCore = ($Version -replace '^[vV]', '') -replace '-beta\.\d+
    Ensure-DotNet10
    $buildScript = Join-Path $RepoDir 'installer\Build\Build-Windows.ps1'
    if (-not (Test-Path -LiteralPath $buildScript)) { Fail "Installer build scripti yok: $buildScript" }
    Write-Step 'Windows installer ve browser arayuzu derleniyor'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $buildScript -UpdateRepositoryOwner $Owner -Version $Version
    if ($LASTEXITCODE -ne 0) { Fail 'Installer derlemesi basarisiz. GitHub kaynak deposu korunuyor; Release olusturulmadi.' }

    $browserZip = Build-BrowserPackage -RepoDir $RepoDir -Version $Version
    $dist = Join-Path $RepoDir 'installer\dist'
    $exe = Join-Path $dist 'BotW-SavageWind-HybridTR-Setup.exe'
    $hashFile = Join-Path $dist 'SHA256.txt'
    if (-not (Test-Path -LiteralPath $exe) -or -not (Test-Path -LiteralPath $hashFile)) { Fail 'Final EXE veya SHA256 dosyasi bulunamadi. Release olusturulmadi.' }

    $computed = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    $recorded = (Get-Content -LiteralPath $hashFile -Raw -Encoding UTF8).Trim().Split(' ')[0].ToLowerInvariant()
    if ($computed -ne $recorded) { Fail 'EXE SHA-256 degeri uyuşmuyor. Release olusturulmadi.' }

    $notes = Join-Path $RepoDir 'docs\RELEASE-NOTES-beta.md'
    if (-not (Test-Path -LiteralPath $notes)) { Fail 'Turkce Release notu bulunamadi.' }

    # An already-published Release is immutable from this publisher's point
    # of view: never move its tag or replace its assets.
    if (Test-RemoteReleaseExists -Gh $Gh -Target $Target -Version $Version) {
        Fail "Bu tag icin bir GitHub Release zaten var: $Version. Mevcut yayin degistirilmeyecek."
    }

    $git = (Get-Command git.exe -ErrorAction Stop).Source
    $headResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'rev-parse','HEAD')
    if ($headResult.ExitCode -ne 0 -or @($headResult.Output).Count -eq 0) { Fail 'Yerel HEAD commit bilgisi okunamadi.' }
    $headCommit = ([string]$headResult.Output[0]).Trim()

    $tagResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'ls-remote','--tags','origin',"refs/tags/$Version","refs/tags/$Version^{}")
    if ($tagResult.ExitCode -ne 0) { Fail 'Uzak tag kontrolu basarisiz.' }
    $tagLines = @($tagResult.Output | ForEach-Object { [string]$_ } | Where-Object { $_ -match '^[0-9a-fA-F]{40,64}\s+refs/tags/' })

    if ($tagLines.Count -eq 0) {
        $localTagResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'tag','--list',$Version)
        if ($localTagResult.ExitCode -ne 0) { Fail 'Yerel tag kontrolu basarisiz.' }
        $localTags = @($localTagResult.Output | ForEach-Object { [string]$_ } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        if ($localTags.Count -gt 0) {
            $localCommitResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'rev-parse',"$Version^{commit}")
            if ($localCommitResult.ExitCode -ne 0 -or @($localCommitResult.Output).Count -eq 0) { Fail 'Yerel tag commit bilgisi okunamadi.' }
            $localTagCommit = ([string]$localCommitResult.Output[0]).Trim()
            if ($localTagCommit -ne $headCommit) {
                $ancestor = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'merge-base','--is-ancestor',$localTagCommit,$headCommit)
                if ($ancestor.ExitCode -ne 0) { Fail "Yerel tag $Version baska bir commit'e ait ve HEAD'in atasi degil. Tag degistirilmeyecek." }
                Write-Warn "Yayina cikmamis yerel tag $Version, guncel main commit'ine guvenli sekilde ilerletiliyor."
                Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'tag','-f','-a',$Version,'-m',"$projectTitle $Version",$headCommit) | Out-Null
            }
        } else {
            Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'tag','-a',$Version,'-m',"$projectTitle $Version",$headCommit) | Out-Null
        }
        Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'push','origin',"refs/tags/$Version") | Out-Null
        Write-Ok "Tag uzak depoya gonderildi: $Version"
    } else {
        $peeled = @($tagLines | Where-Object { $_ -match "refs/tags/$([regex]::Escape($Version))\^\{\}$" })
        $selectedTagLine = if ($peeled.Count -gt 0) { $peeled[0] } else { $tagLines[0] }
        $remoteTagCommit = (($selectedTagLine -split '\s+')[0]).Trim()
        if ($remoteTagCommit -ne $headCommit) {
            $ancestor = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'merge-base','--is-ancestor',$remoteTagCommit,$headCommit)
            if ($ancestor.ExitCode -ne 0) {
                Fail "Uzak tag $Version mevcut HEAD'in atasi degil. Guvenlik icin tag degistirilmeyecek."
            }
            # Re-check immediately before changing a pending tag. A published
            # Release must never have its tag moved by this recovery path.
            if (Test-RemoteReleaseExists -Gh $Gh -Target $Target -Version $Version) {
                Fail "Bu tag icin Release yayinlanmis; tag degistirilmeyecek: $Version"
            }
            Write-Warn "Yarim kalan yayin denemesinden tag mevcut. Release henuz yok ve eski tag HEAD'in atasi; tag guncel commit'e ilerletiliyor."
            Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'tag','-f','-a',$Version,'-m',"$projectTitle $Version",$headCommit) | Out-Null
            Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'push','--force','origin',"refs/tags/$Version") | Out-Null
        } else {
            Write-Ok "Ayni commit'e ait tag zaten mevcut: $Version"
        }
    }

    # Final guard against a duplicate Release created during the build/tag step.
    if (Test-RemoteReleaseExists -Gh $Gh -Target $Target -Version $Version) {
        Fail "Bu tag icin bir GitHub Release yayinlanmis: $Version. Mevcut yayin degistirilmeyecek."
    }

    Write-Step "Beta Release olusturuluyor: $Version"
    Invoke-Native -File $Gh -CliArgs @('release','create',$Version,$exe,$browserZip,$hashFile,'--repo',$Target,'--title',"$projectTitle $Version",'--notes-file',$notes,'--prerelease','--verify-tag') | Out-Null

    $viewResult = Invoke-NativeCapture -File $Gh -CliArgs @('release','view',$Version,'--repo',$Target,'--json','tagName,isPrerelease,assets,url')
    if ($viewResult.ExitCode -ne 0) {
        $detail = (($viewResult.Output | ForEach-Object { [string]$_ }) -join ' ').Trim()
        Fail "Release olusturuldu ancak dogrulama okunamadi: $detail"
    }
    $viewJson = (@($viewResult.Output | ForEach-Object { [string]$_ }) -join "`n")
    try { $releaseInfo = $viewJson | ConvertFrom-Json }
    catch { Fail 'Olusturulan Release JSON bilgisi okunamadi.' }
    if ([string]$releaseInfo.tagName -cne $Version) { Fail 'GitHub Release tag bilgisi beklenen surumle eslesmiyor.' }
    if (-not [bool]$releaseInfo.isPrerelease) { Fail 'GitHub Release prerelease olarak isaretlenmemis.' }
    $assetNames = @($releaseInfo.assets | ForEach-Object { [string]$_.name })
    if ($assetNames -notcontains 'BotW-SavageWind-HybridTR-Setup.exe' -or $assetNames -notcontains 'BotW-SavageWind-HybridTR-Browser.zip' -or $assetNames -notcontains 'SHA256.txt') {
        Fail 'Release olustu ancak EXE, Browser ZIP ve SHA256 dosyalarinin tamami yuklenmis gorunmuyor.'
    }
    Write-Ok "Beta yayini ve uc varlik dogrulandi: https://github.com/$Target/releases/tag/$Version"
}

try {
    if ($env:OS -ne 'Windows_NT') { Fail 'Bu arac Windows 10/11 icin hazirlandi.' }
    Write-Host "`n$projectTitle" -ForegroundColor Green
    Write-Host 'Tek tikla GitHub fork ve yayin hazirligi' -ForegroundColor Gray
    Write-Host "Kaynak: https://github.com/$sourceRepo"
    Write-Host "Hedef ad: $repoName"
    Write-Host "Mod: $Mode | Surum: $tag`n"

    # Validate local release contents before installing tools, signing in, or creating a fork.
    Test-InstallerPayloadSafety -Root $overlayRoot

    Ensure-Git
    $gh = Ensure-Gh
    $owner = Ensure-GitHubSignIn -Gh $gh
    $target = Ensure-Fork -Gh $gh -Owner $owner
    $repoDir = Ensure-RepositoryClone -Gh $gh -Target $target -Owner $owner
    Copy-RepositoryOverlay -Destination $repoDir
    Test-InstallerPayloadSafety -Root $repoDir
    Commit-And-Push -Gh $gh -Target $target -Owner $owner -RepoDir $repoDir

    if ($Mode -eq 'Release' -or $Mode -eq 'All') {
        Publish-Beta -Gh $gh -Target $target -RepoDir $repoDir -Owner $owner -Version $tag
    } else {
        Write-Host "`nKaynak deposu hazir. Final EXE ve QA tamamlandiginda PUBLISH-ALL.cmd ile Beta Release yayinlanabilir." -ForegroundColor Green
    }
    Write-Host "`nIslem tamamlandi." -ForegroundColor Green
    Write-Host "Yerel proje: $repoDir"
}
catch {
    Write-Host "`nISLEM DURDU: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host 'Mevcut yerel dosyalar silinmedi. Sorun giderildikten sonra ayni araci yeniden calistirabilirsin.' -ForegroundColor Yellow
    exit 1
}
, ''
    if ($versionCore -notmatch '^\d+\.\d+\.\d+
    Ensure-DotNet10
    $buildScript = Join-Path $RepoDir 'installer\Build\Build-Windows.ps1'
    if (-not (Test-Path -LiteralPath $buildScript)) { Fail "Installer build scripti yok: $buildScript" }
    Write-Step 'Tek dosyali Windows installer derleniyor'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $buildScript -UpdateRepositoryOwner $Owner -Version $Version
    if ($LASTEXITCODE -ne 0) { Fail 'Installer derlemesi basarisiz. GitHub kaynak deposu korunuyor; Release olusturulmadi.' }

    $dist = Join-Path $RepoDir 'installer\dist'
    $exe = Join-Path $dist 'BotW-SavageWind-HybridTR-Setup.exe'
    $hashFile = Join-Path $dist 'SHA256.txt'
    if (-not (Test-Path -LiteralPath $exe) -or -not (Test-Path -LiteralPath $hashFile)) { Fail 'Final EXE veya SHA256 dosyasi bulunamadi. Release olusturulmadi.' }

    $computed = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    $recorded = (Get-Content -LiteralPath $hashFile -Raw -Encoding UTF8).Trim().Split(' ')[0].ToLowerInvariant()
    if ($computed -ne $recorded) { Fail 'EXE SHA-256 degeri uyuşmuyor. Release olusturulmadi.' }

    $notes = Join-Path $RepoDir 'docs\RELEASE-NOTES-beta.md'
    if (-not (Test-Path -LiteralPath $notes)) { Fail 'Turkce Release notu bulunamadi.' }

    # An already-published Release is immutable from this publisher's point
    # of view: never move its tag or replace its assets.
    if (Test-RemoteReleaseExists -Gh $Gh -Target $Target -Version $Version) {
        Fail "Bu tag icin bir GitHub Release zaten var: $Version. Mevcut yayin degistirilmeyecek."
    }

    $git = (Get-Command git.exe -ErrorAction Stop).Source
    $headResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'rev-parse','HEAD')
    if ($headResult.ExitCode -ne 0 -or @($headResult.Output).Count -eq 0) { Fail 'Yerel HEAD commit bilgisi okunamadi.' }
    $headCommit = ([string]$headResult.Output[0]).Trim()

    $tagResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'ls-remote','--tags','origin',"refs/tags/$Version","refs/tags/$Version^{}")
    if ($tagResult.ExitCode -ne 0) { Fail 'Uzak tag kontrolu basarisiz.' }
    $tagLines = @($tagResult.Output | ForEach-Object { [string]$_ } | Where-Object { $_ -match '^[0-9a-fA-F]{40,64}\s+refs/tags/' })

    if ($tagLines.Count -eq 0) {
        $localTagResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'tag','--list',$Version)
        if ($localTagResult.ExitCode -ne 0) { Fail 'Yerel tag kontrolu basarisiz.' }
        $localTags = @($localTagResult.Output | ForEach-Object { [string]$_ } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        if ($localTags.Count -gt 0) {
            $localCommitResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'rev-parse',"$Version^{commit}")
            if ($localCommitResult.ExitCode -ne 0 -or @($localCommitResult.Output).Count -eq 0) { Fail 'Yerel tag commit bilgisi okunamadi.' }
            $localTagCommit = ([string]$localCommitResult.Output[0]).Trim()
            if ($localTagCommit -ne $headCommit) {
                $ancestor = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'merge-base','--is-ancestor',$localTagCommit,$headCommit)
                if ($ancestor.ExitCode -ne 0) { Fail "Yerel tag $Version baska bir commit'e ait ve HEAD'in atasi degil. Tag degistirilmeyecek." }
                Write-Warn "Yayina cikmamis yerel tag $Version, guncel main commit'ine guvenli sekilde ilerletiliyor."
                Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'tag','-f','-a',$Version,'-m',"$projectTitle $Version",$headCommit) | Out-Null
            }
        } else {
            Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'tag','-a',$Version,'-m',"$projectTitle $Version",$headCommit) | Out-Null
        }
        Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'push','origin',"refs/tags/$Version") | Out-Null
        Write-Ok "Tag uzak depoya gonderildi: $Version"
    } else {
        $peeled = @($tagLines | Where-Object { $_ -match "refs/tags/$([regex]::Escape($Version))\^\{\}$" })
        $selectedTagLine = if ($peeled.Count -gt 0) { $peeled[0] } else { $tagLines[0] }
        $remoteTagCommit = (($selectedTagLine -split '\s+')[0]).Trim()
        if ($remoteTagCommit -ne $headCommit) {
            $ancestor = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'merge-base','--is-ancestor',$remoteTagCommit,$headCommit)
            if ($ancestor.ExitCode -ne 0) {
                Fail "Uzak tag $Version mevcut HEAD'in atasi degil. Guvenlik icin tag degistirilmeyecek."
            }
            # Re-check immediately before changing a pending tag. A published
            # Release must never have its tag moved by this recovery path.
            if (Test-RemoteReleaseExists -Gh $Gh -Target $Target -Version $Version) {
                Fail "Bu tag icin Release yayinlanmis; tag degistirilmeyecek: $Version"
            }
            Write-Warn "Yarim kalan yayin denemesinden tag mevcut. Release henuz yok ve eski tag HEAD'in atasi; tag guncel commit'e ilerletiliyor."
            Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'tag','-f','-a',$Version,'-m',"$projectTitle $Version",$headCommit) | Out-Null
            Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'push','--force','origin',"refs/tags/$Version") | Out-Null
        } else {
            Write-Ok "Ayni commit'e ait tag zaten mevcut: $Version"
        }
    }

    # Final guard against a duplicate Release created during the build/tag step.
    if (Test-RemoteReleaseExists -Gh $Gh -Target $Target -Version $Version) {
        Fail "Bu tag icin bir GitHub Release yayinlanmis: $Version. Mevcut yayin degistirilmeyecek."
    }

    Write-Step "Beta Release olusturuluyor: $Version"
    Invoke-Native -File $Gh -CliArgs @('release','create',$Version,$exe,$hashFile,'--repo',$Target,'--title',"$projectTitle $Version",'--notes-file',$notes,'--prerelease','--verify-tag') | Out-Null

    $viewResult = Invoke-NativeCapture -File $Gh -CliArgs @('release','view',$Version,'--repo',$Target,'--json','tagName,isPrerelease,assets,url')
    if ($viewResult.ExitCode -ne 0) {
        $detail = (($viewResult.Output | ForEach-Object { [string]$_ }) -join ' ').Trim()
        Fail "Release olusturuldu ancak dogrulama okunamadi: $detail"
    }
    $viewJson = (@($viewResult.Output | ForEach-Object { [string]$_ }) -join "`n")
    try { $releaseInfo = $viewJson | ConvertFrom-Json }
    catch { Fail 'Olusturulan Release JSON bilgisi okunamadi.' }
    if ([string]$releaseInfo.tagName -cne $Version) { Fail 'GitHub Release tag bilgisi beklenen surumle eslesmiyor.' }
    if (-not [bool]$releaseInfo.isPrerelease) { Fail 'GitHub Release prerelease olarak isaretlenmemis.' }
    $assetNames = @($releaseInfo.assets | ForEach-Object { [string]$_.name })
    if ($assetNames -notcontains 'BotW-SavageWind-HybridTR-Setup.exe' -or $assetNames -notcontains 'SHA256.txt') {
        Fail 'Release olustu ancak beklenen EXE/SHA256 dosyalarinin ikisi de yuklenmis gorunmuyor.'
    }
    Write-Ok "Beta yayini ve iki dosya dogrulandi: https://github.com/$Target/releases/tag/$Version"
}

try {
    if ($env:OS -ne 'Windows_NT') { Fail 'Bu arac Windows 10/11 icin hazirlandi.' }
    Write-Host "`n$projectTitle" -ForegroundColor Green
    Write-Host 'Tek tikla GitHub fork ve yayin hazirligi' -ForegroundColor Gray
    Write-Host "Kaynak: https://github.com/$sourceRepo"
    Write-Host "Hedef ad: $repoName"
    Write-Host "Mod: $Mode | Surum: $tag`n"

    # Validate local release contents before installing tools, signing in, or creating a fork.
    Test-InstallerPayloadSafety -Root $overlayRoot

    Ensure-Git
    $gh = Ensure-Gh
    $owner = Ensure-GitHubSignIn -Gh $gh
    $target = Ensure-Fork -Gh $gh -Owner $owner
    $repoDir = Ensure-RepositoryClone -Gh $gh -Target $target -Owner $owner
    Copy-RepositoryOverlay -Destination $repoDir
    Test-InstallerPayloadSafety -Root $repoDir
    Commit-And-Push -Gh $gh -Target $target -Owner $owner -RepoDir $repoDir

    if ($Mode -eq 'Release' -or $Mode -eq 'All') {
        Publish-Beta -Gh $gh -Target $target -RepoDir $repoDir -Owner $owner -Version $tag
    } else {
        Write-Host "`nKaynak deposu hazir. Final EXE ve QA tamamlandiginda PUBLISH-ALL.cmd ile Beta Release yayinlanabilir." -ForegroundColor Green
    }
    Write-Host "`nIslem tamamlandi." -ForegroundColor Green
    Write-Host "Yerel proje: $repoDir"
}
catch {
    Write-Host "`nISLEM DURDU: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host 'Mevcut yerel dosyalar silinmedi. Sorun giderildikten sonra ayni araci yeniden calistirabilirsin.' -ForegroundColor Yellow
    exit 1
}
) { Fail "Browser surumu icin Beta etiketi beklenen bicimde degil: $Version" }
    $browserVersion = ($Version -replace '^[vV]', '') + '-browser.1'
    $assemblyVersion = "$versionCore.0"
    $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    if (-not $dotnet) { Fail '.NET 10 SDK bulunamadi; browser backend yayimlanamadi.' }

    Write-Step 'C# yerel browser backend yayinlaniyor'
    & $dotnet.Source publish $serverProject --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false "-p:Version=$versionCore" "-p:InformationalVersion=$browserVersion" "-p:AssemblyVersion=$assemblyVersion" "-p:FileVersion=$assemblyVersion" --output $publishDir
    if ($LASTEXITCODE -ne 0) { Fail "Browser backend publish basarisiz (exit $LASTEXITCODE)." }

    New-Item -ItemType Directory -Force -Path $appRoot | Out-Null
    Copy-Item -Path (Join-Path $publishDir '*') -Destination $appRoot -Recurse -Force
    Copy-Item -LiteralPath (Join-Path $RepoDir '00 Hibrit Yamayı Kur.bat') -Destination $packageRoot
    Copy-Item -LiteralPath (Join-Path $RepoDir 'installer\README_BROWSER_TR.txt') -Destination (Join-Path $appRoot 'README_TR.txt')

    $versionInfo = [ordered]@{
        version = $browserVersion
        releaseTag = $Version
        channel = 'beta'
        updatedUtc = [DateTime]::UtcNow.ToString('o')
    }
    $versionInfo | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $appRoot 'Version.json') -Encoding UTF8

    if (-not (Test-Path -LiteralPath (Join-Path $appRoot 'HybridTR.Server.exe') -PathType Leaf)) { Fail 'Browser server EXE publish cikisinda bulunamadi.' }
    if (-not (Test-Path -LiteralPath (Join-Path $appRoot 'wwwroot\index.html') -PathType Leaf)) { Fail 'Browser arayuzu publish cikisinda bulunamadi.' }
    if (-not (Test-Path -LiteralPath (Join-Path $appRoot 'Updater\Apply-Browser-Update.ps1') -PathType Leaf)) { Fail 'Self-update yardimci betigi publish cikisinda bulunamadi.' }

    $rootItems = @(Get-ChildItem -LiteralPath $packageRoot -Force)
    if ($rootItems.Count -ne 2 -or
        -not ($rootItems | Where-Object { $_.Name -eq '00 Hibrit Yamayı Kur.bat' -and -not $_.PSIsContainer }) -or
        -not ($rootItems | Where-Object { $_.Name -eq 'HybridTR' -and $_.PSIsContainer })) {
        Fail 'Tarayici paketinin kokunde yalnizca ana BAT ve HybridTR klasoru bulunmali.'
    }

    $browserZip = Join-Path $dist 'BotW-SavageWind-HybridTR-Browser.zip'
    Compress-Archive -Path (Join-Path $packageRoot '*') -DestinationPath $browserZip -CompressionLevel Optimal
    $browserHash = (Get-FileHash -LiteralPath $browserZip -Algorithm SHA256).Hash.ToLowerInvariant()
    $hashFile = Join-Path $RepoDir 'installer\dist\SHA256.txt'
    if (-not (Test-Path -LiteralPath $hashFile)) { Fail 'EXE SHA256 dosyasi browser paketi olusturulmadan once bulunamadi.' }
    $browserHashLine = ("{0}  {1}" -f $browserHash, 'BotW-SavageWind-HybridTR-Browser.zip')
    $existingHashText = [IO.File]::ReadAllText($hashFile)
    $separator = if ($existingHashText.EndsWith("`n") -or $existingHashText.EndsWith("`r")) { '' } else { [Environment]::NewLine }
    [IO.File]::AppendAllText($hashFile, $separator + $browserHashLine + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))

    Write-Ok "Tarayici paketi hazir: $browserZip"
    Write-Ok "Browser ZIP SHA-256: $browserHash"
    return $browserZip
}

function Publish-Beta([string]$Gh, [string]$Target, [string]$RepoDir, [string]$Owner, [string]$Version) {
    Ensure-DotNet10
    $buildScript = Join-Path $RepoDir 'installer\Build\Build-Windows.ps1'
    if (-not (Test-Path -LiteralPath $buildScript)) { Fail "Installer build scripti yok: $buildScript" }
    Write-Step 'Tek dosyali Windows installer derleniyor'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $buildScript -UpdateRepositoryOwner $Owner -Version $Version
    if ($LASTEXITCODE -ne 0) { Fail 'Installer derlemesi basarisiz. GitHub kaynak deposu korunuyor; Release olusturulmadi.' }

    $dist = Join-Path $RepoDir 'installer\dist'
    $exe = Join-Path $dist 'BotW-SavageWind-HybridTR-Setup.exe'
    $hashFile = Join-Path $dist 'SHA256.txt'
    if (-not (Test-Path -LiteralPath $exe) -or -not (Test-Path -LiteralPath $hashFile)) { Fail 'Final EXE veya SHA256 dosyasi bulunamadi. Release olusturulmadi.' }

    $computed = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    $recorded = (Get-Content -LiteralPath $hashFile -Raw -Encoding UTF8).Trim().Split(' ')[0].ToLowerInvariant()
    if ($computed -ne $recorded) { Fail 'EXE SHA-256 degeri uyuşmuyor. Release olusturulmadi.' }

    $notes = Join-Path $RepoDir 'docs\RELEASE-NOTES-beta.md'
    if (-not (Test-Path -LiteralPath $notes)) { Fail 'Turkce Release notu bulunamadi.' }

    # An already-published Release is immutable from this publisher's point
    # of view: never move its tag or replace its assets.
    if (Test-RemoteReleaseExists -Gh $Gh -Target $Target -Version $Version) {
        Fail "Bu tag icin bir GitHub Release zaten var: $Version. Mevcut yayin degistirilmeyecek."
    }

    $git = (Get-Command git.exe -ErrorAction Stop).Source
    $headResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'rev-parse','HEAD')
    if ($headResult.ExitCode -ne 0 -or @($headResult.Output).Count -eq 0) { Fail 'Yerel HEAD commit bilgisi okunamadi.' }
    $headCommit = ([string]$headResult.Output[0]).Trim()

    $tagResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'ls-remote','--tags','origin',"refs/tags/$Version","refs/tags/$Version^{}")
    if ($tagResult.ExitCode -ne 0) { Fail 'Uzak tag kontrolu basarisiz.' }
    $tagLines = @($tagResult.Output | ForEach-Object { [string]$_ } | Where-Object { $_ -match '^[0-9a-fA-F]{40,64}\s+refs/tags/' })

    if ($tagLines.Count -eq 0) {
        $localTagResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'tag','--list',$Version)
        if ($localTagResult.ExitCode -ne 0) { Fail 'Yerel tag kontrolu basarisiz.' }
        $localTags = @($localTagResult.Output | ForEach-Object { [string]$_ } | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        if ($localTags.Count -gt 0) {
            $localCommitResult = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'rev-parse',"$Version^{commit}")
            if ($localCommitResult.ExitCode -ne 0 -or @($localCommitResult.Output).Count -eq 0) { Fail 'Yerel tag commit bilgisi okunamadi.' }
            $localTagCommit = ([string]$localCommitResult.Output[0]).Trim()
            if ($localTagCommit -ne $headCommit) {
                $ancestor = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'merge-base','--is-ancestor',$localTagCommit,$headCommit)
                if ($ancestor.ExitCode -ne 0) { Fail "Yerel tag $Version baska bir commit'e ait ve HEAD'in atasi degil. Tag degistirilmeyecek." }
                Write-Warn "Yayina cikmamis yerel tag $Version, guncel main commit'ine guvenli sekilde ilerletiliyor."
                Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'tag','-f','-a',$Version,'-m',"$projectTitle $Version",$headCommit) | Out-Null
            }
        } else {
            Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'tag','-a',$Version,'-m',"$projectTitle $Version",$headCommit) | Out-Null
        }
        Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'push','origin',"refs/tags/$Version") | Out-Null
        Write-Ok "Tag uzak depoya gonderildi: $Version"
    } else {
        $peeled = @($tagLines | Where-Object { $_ -match "refs/tags/$([regex]::Escape($Version))\^\{\}$" })
        $selectedTagLine = if ($peeled.Count -gt 0) { $peeled[0] } else { $tagLines[0] }
        $remoteTagCommit = (($selectedTagLine -split '\s+')[0]).Trim()
        if ($remoteTagCommit -ne $headCommit) {
            $ancestor = Invoke-NativeCapture -File $git -CliArgs @('-C',$RepoDir,'merge-base','--is-ancestor',$remoteTagCommit,$headCommit)
            if ($ancestor.ExitCode -ne 0) {
                Fail "Uzak tag $Version mevcut HEAD'in atasi degil. Guvenlik icin tag degistirilmeyecek."
            }
            # Re-check immediately before changing a pending tag. A published
            # Release must never have its tag moved by this recovery path.
            if (Test-RemoteReleaseExists -Gh $Gh -Target $Target -Version $Version) {
                Fail "Bu tag icin Release yayinlanmis; tag degistirilmeyecek: $Version"
            }
            Write-Warn "Yarim kalan yayin denemesinden tag mevcut. Release henuz yok ve eski tag HEAD'in atasi; tag guncel commit'e ilerletiliyor."
            Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'tag','-f','-a',$Version,'-m',"$projectTitle $Version",$headCommit) | Out-Null
            Invoke-Native -File $git -CliArgs @('-C',$RepoDir,'push','--force','origin',"refs/tags/$Version") | Out-Null
        } else {
            Write-Ok "Ayni commit'e ait tag zaten mevcut: $Version"
        }
    }

    # Final guard against a duplicate Release created during the build/tag step.
    if (Test-RemoteReleaseExists -Gh $Gh -Target $Target -Version $Version) {
        Fail "Bu tag icin bir GitHub Release yayinlanmis: $Version. Mevcut yayin degistirilmeyecek."
    }

    Write-Step "Beta Release olusturuluyor: $Version"
    Invoke-Native -File $Gh -CliArgs @('release','create',$Version,$exe,$hashFile,'--repo',$Target,'--title',"$projectTitle $Version",'--notes-file',$notes,'--prerelease','--verify-tag') | Out-Null

    $viewResult = Invoke-NativeCapture -File $Gh -CliArgs @('release','view',$Version,'--repo',$Target,'--json','tagName,isPrerelease,assets,url')
    if ($viewResult.ExitCode -ne 0) {
        $detail = (($viewResult.Output | ForEach-Object { [string]$_ }) -join ' ').Trim()
        Fail "Release olusturuldu ancak dogrulama okunamadi: $detail"
    }
    $viewJson = (@($viewResult.Output | ForEach-Object { [string]$_ }) -join "`n")
    try { $releaseInfo = $viewJson | ConvertFrom-Json }
    catch { Fail 'Olusturulan Release JSON bilgisi okunamadi.' }
    if ([string]$releaseInfo.tagName -cne $Version) { Fail 'GitHub Release tag bilgisi beklenen surumle eslesmiyor.' }
    if (-not [bool]$releaseInfo.isPrerelease) { Fail 'GitHub Release prerelease olarak isaretlenmemis.' }
    $assetNames = @($releaseInfo.assets | ForEach-Object { [string]$_.name })
    if ($assetNames -notcontains 'BotW-SavageWind-HybridTR-Setup.exe' -or $assetNames -notcontains 'SHA256.txt') {
        Fail 'Release olustu ancak beklenen EXE/SHA256 dosyalarinin ikisi de yuklenmis gorunmuyor.'
    }
    Write-Ok "Beta yayini ve iki dosya dogrulandi: https://github.com/$Target/releases/tag/$Version"
}

try {
    if ($env:OS -ne 'Windows_NT') { Fail 'Bu arac Windows 10/11 icin hazirlandi.' }
    Write-Host "`n$projectTitle" -ForegroundColor Green
    Write-Host 'Tek tikla GitHub fork ve yayin hazirligi' -ForegroundColor Gray
    Write-Host "Kaynak: https://github.com/$sourceRepo"
    Write-Host "Hedef ad: $repoName"
    Write-Host "Mod: $Mode | Surum: $tag`n"

    # Validate local release contents before installing tools, signing in, or creating a fork.
    Test-InstallerPayloadSafety -Root $overlayRoot

    Ensure-Git
    $gh = Ensure-Gh
    $owner = Ensure-GitHubSignIn -Gh $gh
    $target = Ensure-Fork -Gh $gh -Owner $owner
    $repoDir = Ensure-RepositoryClone -Gh $gh -Target $target -Owner $owner
    Copy-RepositoryOverlay -Destination $repoDir
    Test-InstallerPayloadSafety -Root $repoDir
    Commit-And-Push -Gh $gh -Target $target -Owner $owner -RepoDir $repoDir

    if ($Mode -eq 'Release' -or $Mode -eq 'All') {
        Publish-Beta -Gh $gh -Target $target -RepoDir $repoDir -Owner $owner -Version $tag
    } else {
        Write-Host "`nKaynak deposu hazir. Final EXE ve QA tamamlandiginda PUBLISH-ALL.cmd ile Beta Release yayinlanabilir." -ForegroundColor Green
    }
    Write-Host "`nIslem tamamlandi." -ForegroundColor Green
    Write-Host "Yerel proje: $repoDir"
}
catch {
    Write-Host "`nISLEM DURDU: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host 'Mevcut yerel dosyalar silinmedi. Sorun giderildikten sonra ayni araci yeniden calistirabilirsin.' -ForegroundColor Yellow
    exit 1
}
