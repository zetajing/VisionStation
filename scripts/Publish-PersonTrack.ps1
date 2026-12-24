param(
    [switch]$Offline,
    [string]$Dotnet = 'dotnet',
    [string]$Python = 'python',
    [ValidatePattern('^3\.\d+\.\d+$')]
    [string]$PythonVersion = '3.12.10',
    [string]$VcRuntimePath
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

    # 项目发布时已复制 AI 脚本和模型，这里补部署工具。
    if (-not $Offline) {
        Copy-Item -LiteralPath (Join-Path $project_root 'scripts\package-tools\install-ai.ps1') -Destination $package_path
    }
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
        # 隔离模式下脚本目录不会自动加入 sys.path。相对路径允许整包搬迁。
        $version = [version]$PythonVersion
        $abi = "cp$($version.Major)$($version.Minor)"
        $pth = Join-Path $python_path "python$($version.Major)$($version.Minor)._pth"
        $pth_text = Get-Content -LiteralPath $pth -Raw
        $pth_text = $pth_text.Replace('#import site', 'import site')
        Set-Content -LiteralPath $pth -Value ($pth_text.TrimEnd() + "`r`n..\app\AI") -Encoding Ascii

        # 随两个入口部署 VC++ 运行库，避免现场电脑缺少 OpenCV、PyTorch 所需的 DLL。
        if (-not $VcRuntimePath) {
            $pattern = "$env:ProgramFiles\Microsoft Visual Studio\*\*\VC\Redist\MSVC\*\x64\Microsoft.VC*.CRT"
            $VcRuntimePath = Get-ChildItem -Path $pattern -Directory -ErrorAction SilentlyContinue |
                Sort-Object { [version]$_.Parent.Parent.Name } -Descending |
                Select-Object -First 1 -ExpandProperty FullName
        }
        if (-not $VcRuntimePath -or -not (Test-Path -LiteralPath (Join-Path $VcRuntimePath 'msvcp140.dll'))) {
            throw '请用 -VcRuntimePath 指定 Visual Studio 的 Redist\MSVC\<版本>\x64\Microsoft.VC143.CRT 目录。'
        }
        foreach ($directory in @($app_path, $python_path)) {
            Get-ChildItem -LiteralPath $VcRuntimePath -Filter '*.dll' -File | Copy-Item -Destination $directory -Force
        }

        # pip 按构建机解释环境标记，要求主次版本一致，并明确指定目标平台及 ABI。
        $host_version = & $Python -c "import sys; print('%d.%d' % sys.version_info[:2])"
        if ($LASTEXITCODE -ne 0 -or $host_version -ne $version.ToString(2)) {
            throw "请用 -Python 指定 Python $($version.ToString(2)) 的解释器路径。"
        }
        # 发布时直接安装到包内，目标机无需 pip，也不携带重复的 wheel 和字节码缓存。
        $site = Join-Path $python_path 'Lib\site-packages'
        & $Python -m pip install -r src/PersonTrack.AI/requirements.txt --target $site `
            --platform win_amd64 --implementation cp --python-version $PythonVersion --abi $abi `
            --only-binary=:all: --disable-pip-version-check --no-compile
        if ($LASTEXITCODE -ne 0) { throw '预装离线依赖失败。' }

        & (Join-Path $python_path 'python.exe') -B -c "import main, uvicorn, cv2, torch, torchvision, lap, ultralytics"
        if ($LASTEXITCODE -ne 0) { throw '包内 Python 加载 AI 依赖失败，已停止打包。' }
        # 提前导出 Intel GPU 模型，目标机仅需编译本机驱动对应的内核。
        $export = 'from main import DEFAULT_MODEL_PATH; from person_detector import export_openvino; export_openvino(DEFAULT_MODEL_PATH)'
        & (Join-Path $python_path 'python.exe') -B -c $export
        if ($LASTEXITCODE -ne 0) { throw 'OpenVINO 模型导出失败。' }
    }

    $archive_path = $package_path + '.zip'
    # 直接写入整个目录，保留依赖内的隐藏文件，避免逐项调用 PowerShell 压缩大量小文件。
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($package_path, $archive_path, [IO.Compression.CompressionLevel]::Optimal, $true)
    $size_mb = [math]::Round((Get-Item -LiteralPath $archive_path).Length / 1MB, 1)
    Write-Host ('发布目录：' + $package_path)
    Write-Host ('ZIP：' + $archive_path + '（' + $size_mb + ' MB）')
}
finally { Pop-Location }
