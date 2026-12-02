param(
    [string]$Exe = '',
    [string]$Pfx = '',
    [string]$Password = 'lq@2026'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
if ($Exe -eq '') { $Exe = Join-Path $root 'dist\多开浏览器配置管理器.exe' }
if ($Pfx -eq '') { $Pfx = Join-Path $root '证书\MultiBrowser.pfx' }

if (-not (Test-Path $Exe)) { throw "找不到 exe: $Exe" }
if (-not (Test-Path $Pfx)) { throw "找不到证书: $Pfx" }

$cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2(
    $Pfx, $Password,
    [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)

try {
    $r = Set-AuthenticodeSignature -FilePath $Exe -Certificate $cert -HashAlgorithm SHA256 `
            -TimestampServer 'http://timestamp.digicert.com' -ErrorAction Stop
    Write-Host ("已签名（含时间戳）: " + $r.Status)
} catch {
    Write-Host ("时间戳失败，改为不带时间戳签名: " + $_.Exception.Message)
    $r = Set-AuthenticodeSignature -FilePath $Exe -Certificate $cert -HashAlgorithm SHA256 -ErrorAction Stop
    Write-Host ("已签名: " + $r.Status)
}

$v = Get-AuthenticodeSignature $Exe
Write-Host ("签名状态: " + $v.Status)
Write-Host ("发布者  : " + $v.SignerCertificate.Subject)
if ($v.Status -ne 'Valid') {
    Write-Host "提示：自签名证书需要先导入“受信任的根证书颁发机构”才会显示为 Valid，"
    Write-Host "      双击运行 证书\安装证书.cmd 即可。"
}
