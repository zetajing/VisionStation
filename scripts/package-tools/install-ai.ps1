$ErrorActionPreference = 'Stop'
# 安装 PersonTrack.AI 依赖。包内带 python\ 时用包内嵌入式 Python；
# 带 python\wheels 时完全离线安装，否则联网 pip 安装。
$root = $PSScriptRoot
$embedded = Join-Path $root 'python\python.exe'
$py = if (Test-Path -LiteralPath $embedded) { $embedded } else { 'python' }
$requirements = Join-Path $root 'app\AI\requirements.txt'
if (-not (Test-Path -LiteralPath $requirements)) { throw '未找到 app\AI\requirements.txt。' }
# 嵌入式 Python 的 ._pth 是隔离模式：脚本目录不在 sys.path，需把 AI 脚本目录加进去（相对路径，搬迁后仍有效）。
$pth = Join-Path $root 'python\python312._pth'
if (Test-Path -LiteralPath $pth) {
    $pth_text = Get-Content -LiteralPath $pth -Raw
    if ($pth_text -notmatch [regex]::Escape('..\app\AI')) {
        Add-Content -LiteralPath $pth -Value "`r`n..\app\AI"
    }
}
$wheels = Join-Path $root 'python\wheels'
if (Test-Path -LiteralPath $wheels) {
    $site = Join-Path $root 'python\Lib\site-packages'
    New-Item -ItemType Directory -Force -Path $site | Out-Null
    if (-not (Test-Path -LiteralPath (Join-Path $site 'pip'))) {
        $pipWheel = Get-ChildItem -LiteralPath $wheels -Filter 'pip-*.whl' | Select-Object -First 1
        if (-not $pipWheel) { throw '离线包缺少 pip wheel。' }
        $pipZip = Join-Path $env:TEMP ('pipwheel-' + [guid]::NewGuid().ToString('N') + '.zip')
        Copy-Item -LiteralPath $pipWheel.FullName -Destination $pipZip
        Expand-Archive -LiteralPath $pipZip -DestinationPath $site -Force
        Remove-Item -LiteralPath $pipZip -Force
    }
    $install_args = @("-m", "pip", "install", "--no-index", "--no-warn-script-location", "--find-links", $wheels, "-r", $requirements)
} else {
    $install_args = @("-m", "pip", "install", "--no-warn-script-location", "-r", $requirements)
}
# 杀毒软件可能瞬时锁定刚写入的文件（WinError 32），失败后重试一次。
# 用 Start-Process 拿真实退出码，输出落盘后再显示，避免 PowerShell 原生流丢输出。
$ok = $false
for ($attempt = 1; $attempt -le 2; $attempt++) {
    $out_log = Join-Path $env:TEMP ('persontrack-pip-out-' + $attempt + '.log')
    $err_log = Join-Path $env:TEMP ('persontrack-pip-err-' + $attempt + '.log')
    $proc = Start-Process -FilePath $py -ArgumentList $install_args -NoNewWindow -Wait -PassThru -RedirectStandardOutput $out_log -RedirectStandardError $err_log
    Get-Content -LiteralPath $out_log | ForEach-Object { Write-Host $_ }
    Get-Content -LiteralPath $err_log | ForEach-Object { Write-Host $_ }
    if ($proc.ExitCode -eq 0) { $ok = $true; break }
    Write-Host ("安装第 " + $attempt + " 次失败（退出码 " + $proc.ExitCode + "），3 秒后重试。")
    Start-Sleep -Seconds 3
}
if (-not $ok) { throw 'AI 依赖安装失败。' }
Write-Host 'AI 依赖安装完成。下一步运行 start-ai.ps1。'
