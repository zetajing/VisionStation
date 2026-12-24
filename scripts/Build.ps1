$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path -Parent $PSScriptRoot
Push-Location $taskRoot
try {
    dotnet restore VisionStation.sln
    if ($LASTEXITCODE -ne 0) { throw 'NuGet 还原失败。' }
    dotnet build VisionStation.sln -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw '编译失败。' }
    dotnet run --project tests/Vision.Tests/Vision.Tests.csproj -c Release --no-build -- artifacts/test-report.json
    if ($LASTEXITCODE -ne 0) { throw '测试失败。' }
    dotnet run --project tests/PersonTrack.Tests/PersonTrack.Tests.csproj -c Release --no-build -- artifacts/persontrack-test-report.json
    if ($LASTEXITCODE -ne 0) { throw 'PersonTrack 测试失败。' }
}
finally { Pop-Location }
