$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' }

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$final = Join-Path $dist '多开浏览器配置管理器.exe'
$stage = Join-Path $dist '_build_new.exe'
$sources = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object { $_.FullName }
$icon = Join-Path $root 'src\app.ico'

$args = @(
    '/nologo'
    '/target:winexe'
    '/platform:anycpu'
    '/optimize+'
    '/debug-'
    '/warn:2'
    "/win32manifest:$(Join-Path $root 'src\app.manifest')"
    "/out:$stage"
    '/r:System.dll'
    '/r:System.Core.dll'
    '/r:System.Drawing.dll'
    '/r:System.Windows.Forms.dll'
    '/r:System.Xml.dll'
    '/r:System.Runtime.Serialization.dll'
    '/r:System.Management.dll'
)
if (Test-Path $icon) { $args += "/win32icon:$icon" }
$args += $sources

& $csc @args
if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码 $LASTEXITCODE" }
Write-Host "编译成功: $stage"

# 自动签名（证书存在时）
$pfx = Join-Path $root '证书\MultiBrowser.pfx'
$signScript = Join-Path $root 'tools\sign.ps1'
if ((Test-Path $pfx) -and (Test-Path $signScript)) {
    try {
        & $signScript -Exe $stage -Pfx $pfx | Out-Host
    } catch {
        Write-Warning ("签名失败（程序仍可用，但会显示为未知发布者）：" + $_.Exception.Message)
    }
} else {
    Write-Warning '未找到 证书\MultiBrowser.pfx，跳过签名。'
}

# 落地：旧文件若被正在运行的程序占用，就把它挪到 _旧版本 目录
if (Test-Path $final) {
    try {
        Remove-Item $final -Force -ErrorAction Stop
    } catch {
        $oldDir = Join-Path $dist '_旧版本'
        New-Item -ItemType Directory -Force -Path $oldDir | Out-Null
        $oldName = '多开浏览器配置管理器_' + (Get-Date -Format 'HHmmss') + '.exe'
        Move-Item $final (Join-Path $oldDir $oldName) -Force
        Write-Warning "旧程序正在运行，已移到 dist\_旧版本\$oldName（关闭后可删除）"
    }
}
Move-Item $stage $final -Force
Write-Host "已就位: $final"

$v = Get-AuthenticodeSignature $final
Write-Host ("签名: " + $v.Status)
Get-ChildItem $dist | Select-Object Name, Length, LastWriteTime