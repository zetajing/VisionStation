$ErrorActionPreference = 'Stop'
# 安装 PersonTrack.AI 依赖。包内带 python\ 时用包内嵌入式 Python；
# 带 python\wheels 时完全离线安装，否则联网 pip 安装。
$root = $PSScriptRoot
$embedded = Join-Path $root 'python\python.exe'
$py = if (Test-Path -LiteralPath $embedded) { $embedded } else { 'python' }
$requirements = Join-Path $root 'app\AI\requirements.txt'
if (-not (Test-Path -LiteralPath $requirements)) { throw '未找到 app\AI\requirements.txt。' }
$wheels = Join-Path $root 'python\wheels'
if (Test-Path -LiteralPath $embedded) {
    if (-not (Test-Path -LiteralPath $wheels)) { throw '离线包缺少 wheels 目录。' }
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
    $install_args = @("-m", "pip", "install", "--disable-pip-version-check", "--no-index", "--no-warn-script-location", "--find-links", ('"' + $wheels + '"'), "-r", ('"' + $requirements + '"'))
} else {
    $install_args = @("-m", "pip", "install", "--disable-pip-version-check", "--no-warn-script-location", "-r", ('"' + $requirements + '"'))
}
# 杀毒软件可能瞬时锁定刚写入的文件（WinError 32），失败后重试一次。
# Start-Process 会把参数拼成一行，路径需显式加双引号。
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
Write-Host 'AI 依赖安装完成。请打开 app\PersonTrack.exe，默认地址下将自动启动 AI。'
