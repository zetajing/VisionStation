$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path -Parent $PSScriptRoot
$taskOutput = Join-Path $taskRoot ('artifacts\ui-check\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$taskPreviousData = [Environment]::GetEnvironmentVariable('VISIONSTATION_DATA_DIR')
Push-Location $taskRoot
try {
    dotnet build src/Vision.Desktop/Vision.Desktop.csproj -c Release
    if ($LASTEXITCODE -ne 0) { throw '编译失败。' }
    $env:VISIONSTATION_DATA_DIR = Join-Path $taskOutput 'data'
    $taskExecutable = Join-Path $taskRoot 'src\Vision.Desktop\bin\Release\net8.0-windows\VisionStation.exe'
    $taskProcess = Start-Process -FilePath $taskExecutable -ArgumentList @('--render-check', ('"' + $taskOutput + '"')) -WindowStyle Hidden -PassThru
    if (-not $taskProcess.WaitForExit(60000)) {
        $taskProcess.Kill()
        throw '界面验证超过 60 秒，已结束本次启动的诊断进程。'
    }
    if ($taskProcess.ExitCode -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $taskOutput 'render-report.json'))) {
        throw ('界面验证失败，请查看：' + $taskOutput)
    }
    Get-Content -LiteralPath (Join-Path $taskOutput 'render-report.json')
    Write-Host ('截图目录：' + $taskOutput)
}
finally {
    [Environment]::SetEnvironmentVariable('VISIONSTATION_DATA_DIR', $taskPreviousData)
    Pop-Location
}
