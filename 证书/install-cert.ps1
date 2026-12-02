param([switch]$Quiet)
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$cerPath = Join-Path $root 'MultiBrowser.cer'
$exe = Join-Path (Split-Path -Parent $root) 'dist\多开浏览器配置管理器.exe'

if (-not (Test-Path $cerPath)) { throw "找不到证书文件: $cerPath" }

function Test-Admin {
    $id = [System.Security.Principal.WindowsIdentity]::GetCurrent()
    $p = New-Object System.Security.Principal.WindowsPrincipal($id)
    return $p.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Install-To([string]$storeName, [string]$location, [System.Security.Cryptography.X509Certificates.X509Certificate2]$cert) {
    try {
        $store = New-Object System.Security.Cryptography.X509Certificates.X509Store($storeName, $location)
        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        $store.Add($cert)
        $store.Close()
        Write-Host ("  已导入 " + $location + "\" + $storeName)
        return $true
    } catch {
        Write-Host ("  导入 " + $location + "\" + $storeName + " 失败: " + $_.Exception.Message)
        return $false
    }
}

$cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($cerPath)
Write-Host ("证书: " + $cert.Subject)
Write-Host ("指纹: " + $cert.Thumbprint)
Write-Host ""

# 当前用户（不需要管理员）
Install-To 'Root' 'CurrentUser' $cert | Out-Null
Install-To 'TrustedPublisher' 'CurrentUser' $cert | Out-Null

# 本机（UAC 提示里显示发布者名称，需要管理员）
if (Test-Admin) {
    Install-To 'Root' 'LocalMachine' $cert | Out-Null
    Install-To 'TrustedPublisher' 'LocalMachine' $cert | Out-Null
} else {
    Write-Host "  未以管理员运行，跳过 LocalMachine（UAC 弹窗里仍会显示“未知发布者”）。"
    Write-Host "  如需彻底显示发布者，请右键本脚本 -> 以管理员身份运行。"
}

Write-Host ""
if (Test-Path $exe) {
    $v = Get-AuthenticodeSignature $exe
    Write-Host ("数字签名校验: " + $v.Status)
    if ($v.SignerCertificate) { Write-Host ("发布者      : " + $v.SignerCertificate.Subject) }
    if ($v.Status -eq 'Valid') { Write-Host "完成：签名有效。" }
    else { Write-Host "仍未生效的话，重启资源管理器或重启系统后再看。" }
}
if (-not $Quiet) { Write-Host ""; Write-Host "按回车键退出..."; Read-Host | Out-Null }
