$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path -Parent $PSScriptRoot
$taskOutput = Join-Path $taskRoot ('artifacts\persontrack-ui-check\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$taskPreviousData = [Environment]::GetEnvironmentVariable('PERSONTRACK_DATA_DIR')
Push-Location $taskRoot
try {
    dotnet build src/PersonTrack.Desktop/PersonTrack.Desktop.csproj -c Release
    if ($LASTEXITCODE -ne 0) { throw '编译失败。' }
    $env:PERSONTRACK_DATA_DIR = Join-Path $taskOutput 'data'
    $taskExecutable = Join-Path $taskRoot 'src\PersonTrack.Desktop\bin\Release\net8.0-windows\PersonTrack.exe'
    # 使用 .NET Process 而不是 Start-Process：后者在本机自动化环境会卡住不返回。
    $taskStart = [System.Diagnostics.ProcessStartInfo]::new()
    $taskStart.FileName = $taskExecutable
    $taskStart.Arguments = '--render-check "' + $taskOutput + '"'
    $taskStart.UseShellExecute = $false
    $taskProcess = [System.Diagnostics.Process]::Start($taskStart)
    if (-not $taskProcess.WaitForExit(120000)) {
        $taskProcess.Kill()
        throw '界面验证超过 120 秒，已结束本次启动的诊断进程。'
    }
    if ($taskProcess.ExitCode -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $taskOutput 'render-report.json'))) {
        throw ('界面验证失败，请查看：' + $taskOutput)
    }
    Get-Content -LiteralPath (Join-Path $taskOutput 'render-report.json')
    Write-Host ('截图目录：' + $taskOutput)
}
finally {
    [Environment]::SetEnvironmentVariable('PERSONTRACK_DATA_DIR', $taskPreviousData)
    Pop-Location
}

