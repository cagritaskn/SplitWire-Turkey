<#
.SYNOPSIS
    Builds SplitWire-Turkey from the repository layout and produces the release ZIP
    and the Inno Setup installer. Used both locally (build_version.bat /
    build_simple.bat) and by GitHub Actions.

.PARAMETER Version
    Version to stamp (x.y.z). Defaults to <Version> in SplitWireTurkey.csproj.
.PARAMETER UpdateSources
    Also write the version into SplitWireTurkey.csproj (like the old build_version.bat).
.PARAMETER NoInstaller
    Skip the Inno Setup step.
.PARAMETER NoZip
    Skip the ZIP step.
.PARAMETER OutDir
    Where the ZIP and the setup exe are written. Default: <repo>\dist
.PARAMETER CopyTo
    Optional extra folder (e.g. your Desktop) to copy the finished ZIP/setup into.

Output layout (same as the published releases):
    dist\stage\                       -> app files + res\ + Prerequisites\ (ZIP root)
    dist\SplitWire-Turkey-ZIP-Windows-<ver>.zip
    dist\SplitWire-Turkey-Setup-Windows-<ver>.exe
#>
[CmdletBinding()]
param(
    [string]$Version,
    [switch]$UpdateSources,
    [switch]$NoInstaller,
    [switch]$NoZip,
    [string]$OutDir,
    [string]$CopyTo
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2.0

$SrcDir   = $PSScriptRoot
$RepoRoot = Split-Path $SrcDir -Parent
$ProjDir  = Join-Path $SrcDir 'SplitWireTurkey'
$Csproj   = Join-Path $ProjDir 'SplitWireTurkey.csproj'
$Iss      = Join-Path $SrcDir 'SplitWire-Turkey-Setup.iss'
$PrereqSrc = Join-Path $SrcDir 'Prerequisites'
if (-not $OutDir) { $OutDir = Join-Path $RepoRoot 'dist' }
$Stage    = Join-Path $OutDir 'stage'
$Cache    = Join-Path $RepoRoot '.build-cache'

function Step([string]$m) { Write-Host "`n==> $m" -ForegroundColor Cyan }
function Fail([string]$m) { Write-Host "HATA: $m" -ForegroundColor Red; exit 1 }

# ---------------------------------------------------------------- version ---
[xml]$projXml = Get-Content $Csproj -Raw
$csprojVersion = ($projXml.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ }) | Select-Object -First 1
if (-not $Version) { $Version = $csprojVersion }
if ($Version -notmatch '^\d+\.\d+\.\d+$') { Fail "Gecersiz versiyon: '$Version' (beklenen bicim: 1.5.8)" }
Write-Host "SplitWire-Turkey build - versiyon $Version"

# .NET major version comes from <TargetFramework> (net8.0-windows -> 8): the runtime
# installers bundled into the setup and the setup's runtime check follow it.
$targetFramework = ($projXml.Project.PropertyGroup | ForEach-Object { $_.TargetFramework } | Where-Object { $_ }) | Select-Object -First 1
$tfm = [regex]::Match([string]$targetFramework, '^net(\d+)\.0-windows')
if (-not $tfm.Success) { Fail "TargetFramework okunamadi: '$targetFramework'" }
$NetMajor = $tfm.Groups[1].Value
$NetVer = "$NetMajor.0"
Write-Host "Hedef: $targetFramework (.NET $NetVer Desktop Runtime)"

if ($UpdateSources -and $Version -ne $csprojVersion) {
    Step "csproj versiyonu $csprojVersion -> $Version"
    $text = [IO.File]::ReadAllText($Csproj)
    $text = [regex]::Replace($text, '<Version>[^<]*</Version>', "<Version>$Version</Version>")
    [IO.File]::WriteAllText($Csproj, $text, (New-Object Text.UTF8Encoding($false)))
}

# ------------------------------------------------------------------ build ---
Step 'dotnet build (Release)'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Fail ".NET SDK bulunamadi. .NET $NetMajor SDK kurun." }
$binDir = Join-Path $ProjDir "bin\Release\$targetFramework"
foreach ($d in 'bin', 'obj') { $p = Join-Path $ProjDir $d; if (Test-Path $p) { Remove-Item $p -Recurse -Force } }
& dotnet build $Csproj -c Release -nologo "-p:Version=$Version"
if ($LASTEXITCODE -ne 0) { Fail 'dotnet build basarisiz.' }
if (-not (Test-Path (Join-Path $binDir 'SplitWire-Turkey.exe'))) { Fail "SplitWire-Turkey.exe bulunamadi: $binDir" }

# ------------------------------------------------------------------ stage ---
Step "Paket klasoru hazirlaniyor: $Stage"
if (Test-Path $Stage) { Remove-Item $Stage -Recurse -Force }
New-Item -ItemType Directory -Force $Stage | Out-Null

# 1) application files (no pdb / deps.json)
Get-ChildItem $binDir -File | Where-Object { $_.Extension -notin '.pdb', '.xml' -and $_.Name -notlike '*.deps.json' } |
    Copy-Item -Destination $Stage

# 2) res\ = Resources minus the assets that are only embedded into the exe
$resOut = Join-Path $Stage 'res'
$uiOnly = @(
    'Flags', 'Languages\PLACEHOLDER',
    'Poppins-Regular.ttf', 'Poppins-Bold.ttf', 'Montserrat-VariableFont_wght.ttf',
    'darkmode.png', 'lightmode.png', 'language.png', 'language_darkmode.png',
    'splitwire-logo-128_inverted.png', 'splitwireturkeytext_inverted.png', 'loading.gif'
)
$resSrc = Join-Path $ProjDir 'Resources'
& robocopy $resSrc $resOut /E /NFL /NDL /NJH /NJS /NP /XF PLACEHOLDER .placeholder query *.log | Out-Null
if ($LASTEXITCODE -ge 8) { Fail "res kopyalama basarisiz (robocopy $LASTEXITCODE)" }
foreach ($u in $uiOnly) { $p = Join-Path $resOut $u; if (Test-Path $p) { Remove-Item $p -Recurse -Force } }

# Shell scripts must reach cygwin with LF line endings.
$crlf = Get-ChildItem $resOut -Recurse -Include *.sh, *.lua -File | Where-Object {
    $b = [IO.File]::ReadAllBytes($_.FullName); ([Text.Encoding]::ASCII.GetString($b)).Contains("`r`n") }
if ($crlf) { Fail ("CRLF satir sonlu betikler var (cygwin'de calismaz):`n  " + (($crlf | ForEach-Object FullName) -join "`n  ")) }

# 3) Prerequisites
$prereqOut = Join-Path $Stage 'Prerequisites'
$netOut = Join-Path $prereqOut ".NET $NetVer"
New-Item -ItemType Directory -Force $netOut | Out-Null
foreach ($f in 'VC_redist.x64.exe', 'Windows.Packet.Filter.3.6.1.1.x64.msi') {
    $p = Join-Path $PrereqSrc $f
    if (-not (Test-Path $p)) { Fail "Eksik on gereksinim: $p" }
    Copy-Item $p $prereqOut
}

# .NET Desktop Runtime installers are too large for the repository: use the ones
# placed in src\Prerequisites\.NET <major>.0 if any, otherwise download the latest <major>.0.x.
New-Item -ItemType Directory -Force $Cache | Out-Null
foreach ($arch in 'x64', 'x86') {
    $local = Get-ChildItem (Join-Path $PrereqSrc ".NET $NetVer") -Filter "windowsdesktop-runtime-$NetVer.*-win-$arch.exe" -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending | Select-Object -First 1
    if (-not $local) {
        $local = Get-ChildItem $Cache -Filter "windowsdesktop-runtime-$NetVer.*-win-$arch.exe" -ErrorAction SilentlyContinue |
            Sort-Object Name -Descending | Select-Object -First 1
    }
    if (-not $local) {
        Step ".NET $NetVer Desktop Runtime ($arch) indiriliyor"
        $tmp = Join-Path $Cache "runtime-$arch.download"
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest "https://aka.ms/dotnet/$NetVer/windowsdesktop-runtime-win-$arch.exe" -OutFile $tmp -UseBasicParsing
        $ver = (Get-Item $tmp).VersionInfo.ProductVersion
        $m = [regex]::Match([string]$ver, "^($NetMajor\.0\.\d+)")
        if (-not $m.Success) { Fail ".NET runtime surumu okunamadi ($ver)" }
        $sig = Get-AuthenticodeSignature $tmp
        if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'Microsoft Corporation') { Fail ".NET runtime imzasi gecersiz: $($sig.Status)" }
        $name = "windowsdesktop-runtime-$($m.Groups[1].Value)-win-$arch.exe"
        Move-Item $tmp (Join-Path $Cache $name) -Force
        $local = Get-Item (Join-Path $Cache $name)
    }
    Write-Host "  $arch runtime: $($local.Name)"
    Copy-Item $local.FullName $netOut
}

# -------------------------------------------------------------------- zip ---
$zipName = "SplitWire-Turkey-ZIP-Windows-$Version.zip"
$zipPath = Join-Path $OutDir $zipName
$setupName = "SplitWire-Turkey-Setup-Windows-$Version"
$setupPath = Join-Path $OutDir "$setupName.exe"
if (-not $NoZip) {
    Step "ZIP olusturuluyor: $zipName"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    $sevenZip = @("$env:ProgramFiles\7-Zip\7z.exe", "${env:ProgramFiles(x86)}\7-Zip\7z.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $sevenZip) { $c = Get-Command 7z -ErrorAction SilentlyContinue; if ($c) { $sevenZip = $c.Source } }
    if ($sevenZip) {
        Push-Location $Stage
        try { & $sevenZip a -tzip -mx=7 $zipPath '*' | Out-Null; if ($LASTEXITCODE -ne 0) { Fail '7z basarisiz.' } }
        finally { Pop-Location }
    } else {
        Compress-Archive -Path (Join-Path $Stage '*') -DestinationPath $zipPath -CompressionLevel Optimal
    }
}

# -------------------------------------------------------------- installer ---
if (-not $NoInstaller) {
    Step "Kurulum dosyasi olusturuluyor: $setupName.exe"
    $iscc = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $iscc) { $c = Get-Command ISCC -ErrorAction SilentlyContinue; if ($c) { $iscc = $c.Source } }
    if (-not $iscc) { Fail 'Inno Setup 6 (ISCC.exe) bulunamadi. Kurulum icin: winget install JRSoftware.InnoSetup' }
    & $iscc /Q "/DMyAppVersion=$Version" "/DSourceDir=$Stage" "/DNetMajor=$NetMajor" "/O$OutDir" "/F$setupName" $Iss
    if ($LASTEXITCODE -ne 0) { Fail "ISCC basarisiz ($LASTEXITCODE)." }
}

# ---------------------------------------------------------------- summary ---
Step 'Tamamlandi'
foreach ($p in $zipPath, $setupPath) {
    if (Test-Path $p) {
        $h = (Get-FileHash $p -Algorithm SHA256).Hash
        Write-Host ("  {0}  ({1:N1} MB)  SHA256 {2}" -f $p, ((Get-Item $p).Length / 1MB), $h)
        if ($CopyTo) { Copy-Item $p $CopyTo -Force; Write-Host "    -> $CopyTo" }
    }
}
