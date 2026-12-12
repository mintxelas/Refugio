# Builds publish-pi/refugio-linux-arm64.zip: self-contained linux-arm64 publish plus the service unit.
# Uses the Windows bsdtar (not Git's GNU tar) because Compress-Archive writes backslash paths that break on Linux.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'publish-pi'
$stage = Join-Path $out 'refugio'
$zip = Join-Path $out 'refugio-linux-arm64.zip'

Remove-Item $stage, $zip -Recurse -Force -ErrorAction SilentlyContinue
dotnet publish (Join-Path $root 'src/Refugio.Web') -c Release -r linux-arm64 --self-contained -o $stage
if ($LASTEXITCODE) { throw 'publish failed' }

Copy-Item (Join-Path $PSScriptRoot 'refugio.service') $stage
& "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C $stage .
if ($LASTEXITCODE) { throw 'zip failed' }

Write-Host "Built $zip"
