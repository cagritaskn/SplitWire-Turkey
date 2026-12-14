<#
.SYNOPSIS
    Builds a slim sing-box for the TUN method from the official source.

.DESCRIPTION
    The official sing-box release for Windows is built with every feature tag and is about
    82 MB. The TUN method only needs the TUN inbound with the gVisor stack, DoH, sniffing,
    the resolve action and TLS fragmentation, all of which are in the core except gVisor.
    Building with only "with_gvisor" gives a binary of about 40 MB that behaves the same for
    this use (tested on Türk Telekom with the Discord desktop app).

    The script clones the given tag of github.com/SagerNet/sing-box, checks that the tag
    points at the expected commit, builds with the release LDFLAGS of that tag and writes
    the result to SplitWireTurkey\Resources\singbox\sing-box.exe (unless -OutFile is given)
    together with VERSION.txt.

    Needs Go (https://go.dev/dl/, or: winget install GoLang.Go) and git.

.PARAMETER Tag
    sing-box release tag. Default: v1.14.9
.PARAMETER Commit
    Expected commit of the tag (protects against a moved tag). Default: the v1.14.9 commit.
.PARAMETER OutFile
    Where to write the binary. Default: SplitWireTurkey\Resources\singbox\sing-box.exe
#>
[CmdletBinding()]
param(
    [string]$Tag = 'v1.14.9',
    [string]$Commit = '45705f2fd5aaece9b64ee55802b5ec04e658c6a0',
    [string]$OutFile
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (-not $OutFile) { $OutFile = Join-Path $root 'SplitWireTurkey\Resources\singbox\sing-box.exe' }

foreach ($tool in 'go', 'git') {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) { throw "$tool was not found in PATH." }
}

$work = Join-Path ([IO.Path]::GetTempPath()) ("sing-box-build-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
try {
    git clone --quiet --depth 1 --branch $Tag https://github.com/SagerNet/sing-box.git $work
    if ($LASTEXITCODE -ne 0) { throw "git clone failed." }

    $head = (git -C $work rev-parse HEAD).Trim()
    if ($head -ne $Commit) { throw "Tag $Tag points at $head, expected $Commit. Check the release and update -Commit." }

    $version = $Tag.TrimStart('v')
    $releaseFlags = (Get-Content (Join-Path $work 'release\LDFLAGS') -Raw).Trim()
    $ldflags = "-X 'github.com/sagernet/sing-box/constant.Version=$version' $releaseFlags -s -w -buildid="
    $tags = 'with_gvisor,badlinkname,tfogo_checklinkname0'

    $env:CGO_ENABLED = '0'
    $env:GOOS = 'windows'
    $env:GOARCH = 'amd64'
    Push-Location $work
    try {
        go build -trimpath -tags $tags -ldflags $ldflags -o $OutFile ./cmd/sing-box
        if ($LASTEXITCODE -ne 0) { throw "go build failed." }
    }
    finally {
        Pop-Location
    }

    $goVersion = (go env GOVERSION).Trim()
    $size = [math]::Round((Get-Item $OutFile).Length / 1MB, 1)
    $hash = (Get-FileHash $OutFile -Algorithm SHA256).Hash
    $versionFile = Join-Path (Split-Path $OutFile) 'VERSION.txt'
    @(
        "sing-box $version (https://github.com/SagerNet/sing-box/releases/tag/$Tag), windows-amd64. GPL-3.0-or-later."
        "Built from unmodified upstream source, commit $Commit, with $goVersion and tags: $tags"
        "(only the features the TUN method uses; the official release has all tags and is about twice the size)."
        "Rebuild: src\build-singbox.ps1 -Tag $Tag -Commit $Commit"
        "SHA256: $hash"
    ) | Set-Content -Path $versionFile -Encoding utf8

    Write-Host "sing-box $version -> $OutFile ($size MB, SHA256 $hash)"
}
finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}
