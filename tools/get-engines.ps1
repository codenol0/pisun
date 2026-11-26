# Downloads the VPN engines pisun drives into .\bin, from their official GitHub releases,
# and refuses to keep anything whose SHA-256 does not match the pinned value.
#   sing-box  (GPL-3.0)  https://github.com/SagerNet/sing-box
#   Xray-core (MPL-2.0)  https://github.com/XTLS/Xray-core
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$bin = Join-Path $root "bin"
$licenses = Join-Path $bin "licenses"
New-Item -ItemType Directory -Force $bin, $licenses | Out-Null
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$engines = @(
  @{ Name = "sing-box"; Version = "1.14.4"
     Url = "https://github.com/SagerNet/sing-box/releases/download/v1.14.4/sing-box-1.14.4-windows-amd64.zip"
     Sha256 = "99185d75d314a07dbba4a130c8ad986cbeb629a07927975636b341ca61f991df"
     Exe = "sing-box.exe"; License = "LICENSE" },
  @{ Name = "xray"; Version = "26.11.9"
     Url = "https://github.com/XTLS/Xray-core/releases/download/v26.11.9/Xray-windows-64.zip"
     Sha256 = "1262522266337b824f07beb8e1375786b437683b3890105469088f8e17e0a69d"
     Exe = "xray.exe"; License = "LICENSE" }
)

foreach ($e in $engines) {
  $tmp = Join-Path ([IO.Path]::GetTempPath()) ("pisun-" + [Guid]::NewGuid().ToString("N"))
  New-Item -ItemType Directory $tmp | Out-Null
  try {
    Write-Host "Downloading $($e.Name) $($e.Version)..."
    $zip = Join-Path $tmp "engine.zip"
    Invoke-WebRequest -Uri $e.Url -OutFile $zip -UseBasicParsing
    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
    if ($hash -ne $e.Sha256) { throw "$($e.Name): SHA-256 mismatch ($hash). Not installing." }
    Expand-Archive $zip -DestinationPath (Join-Path $tmp "x")
    $exe = Get-ChildItem -Recurse (Join-Path $tmp "x") -Filter $e.Exe | Select-Object -First 1
    Copy-Item $exe.FullName $bin -Force
    $lic = Get-ChildItem -Recurse (Join-Path $tmp "x") -Filter $e.License | Select-Object -First 1
    if ($lic) { Copy-Item $lic.FullName (Join-Path $licenses "$($e.Name)-LICENSE.txt") -Force }
    Write-Host "  ok, checksum verified"
  } finally { Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue }
}
Write-Host "Engines are in $bin"
