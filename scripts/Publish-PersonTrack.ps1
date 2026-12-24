param(
    [switch]$Offline,
    [string]$Dotnet = 'dotnet',
    [string]$Python = 'python',
    [string]$PythonVersion = '3.12.10'
)

$ErrorActionPreference = 'Stop'
$project_root = Split-Path -Parent $PSScriptRoot
Push-Location $project_root
try {
    $model_source = Join-Path $project_root 'src\PersonTrack.AI\models\yolo11s.pt'
    if (-not (Test-Path -LiteralPath $model_source)) { throw '未找到 src\PersonTrack.AI\models\yolo11s.pt，请先准备模型。' }

    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
    $package_path = Join-Path $project_root "artifacts\release\PersonTrack-win-x64-$stamp"
    $app_path = Join-Path $package_path 'app'

    # 自包含发布：目标机无需安装 .NET 运行时。
    & $Dotnet publish src/PersonTrack.Desktop/PersonTrack.Desktop.csproj -c Release -r win-x64 --self-contained true -o $app_path -m:1 -p:UseSharedCompilation=false
    if ($LASTEXITCODE -ne 0) { throw '发布失败。' }

    # 发布输出已带 AI 脚本（csproj 复制），这里补模型与部署工具。
    $ai_models = Join-Path $app_path 'AI\models'
    New-Item -ItemType Directory -Force -Path $ai_models | Out-Null
    Copy-Item -LiteralPath $model_source -Destination $ai_models
    Copy-Item -LiteralPath (Join-Path $project_root 'scripts\package-tools\install-ai.ps1') -Destination $package_path
    Copy-Item -LiteralPath (Join-Path $project_root 'scripts\package-tools\start-ai.ps1') -Destination $package_path
    Copy-Item -LiteralPath (Join-Path $project_root 'scripts\package-tools\部署说明.txt') -Destination $package_path
    Copy-Item -LiteralPath (Join-Path $project_root 'docs\PERSONTRACK.md') -Destination $package_path

    if ($Offline) {
        $python_path = Join-Path $package_path 'python'
        New-Item -ItemType Directory -Force -Path $python_path | Out-Null
        $embed_zip = Join-Path $env:TEMP "python-$PythonVersion-embed-amd64.zip"
        if (-not (Test-Path -LiteralPath $embed_zip)) {
            $urls = @(
                "https://registry.npmmirror.com/-/binary/python/$PythonVersion/python-$PythonVersion-embed-amd64.zip",
                "https://mirrors.huaweicloud.com/python/$PythonVersion/python-$PythonVersion-embed-amd64.zip",
                "https://www.python.org/ftp/python/$PythonVersion/python-$PythonVersion-embed-amd64.zip"
            )
            $downloaded = $false
            foreach ($url in $urls) {
                try {
                    Invoke-WebRequest -Uri $url -OutFile $embed_zip -UseBasicParsing -TimeoutSec 120
                    $downloaded = $true
                    break
                } catch { Write-Host ("下载失败，换镜像：" + $url) }
            }
            if (-not $downloaded) { throw '嵌入式 Python 下载失败。' }
        }
        Expand-Archive -LiteralPath $embed_zip -DestinationPath $python_path -Force
        # 嵌入式 Python 默认禁用 site-packages，打开后才能 pip 安装第三方库。
        $pth = Join-Path $python_path 'python312._pth'
        $pth_text = Get-Content -LiteralPath $pth -Raw
        $pth_text = $pth_text.Replace('#import site', 'import site')
        Set-Content -LiteralPath $pth -Value $pth_text -NoNewline

        $wheels = Join-Path $python_path 'wheels'
        New-Item -ItemType Directory -Force -Path $wheels | Out-Null
        & $Python -m pip download -r src/PersonTrack.AI/requirements.txt -d $wheels --only-binary=:all: --disable-pip-version-check
        if ($LASTEXITCODE -ne 0) { throw '离线依赖下载失败。' }
        & $Python -m pip download pip -d $wheels --only-binary=:all: --disable-pip-version-check
        if ($LASTEXITCODE -ne 0) { throw 'pip wheel 下载失败。' }
    }

    $archive_path = $package_path + '.zip'
    Compress-Archive -LiteralPath $package_path -DestinationPath $archive_path
    $size_mb = [math]::Round((Get-Item -LiteralPath $archive_path).Length / 1MB, 1)
    Write-Host ('发布目录：' + $package_path)
    Write-Host ('ZIP：' + $archive_path + '（' + $size_mb + ' MB）')
}
finally { Pop-Location }
