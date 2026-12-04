param(
    [ValidateSet('net10.0', 'net8.0')][string]$Framework = 'net10.0',
    [string]$Dotnet = 'dotnet',
    [string]$RuntimeVersion,
    [string]$InduLinkDir
)

$ErrorActionPreference = 'Stop'
$project_root = Split-Path -Parent $PSScriptRoot
Push-Location $project_root
try {
    $sdk = (& $Dotnet --version)
    if ($LASTEXITCODE -ne 0) { throw '无法启动 .NET SDK。' }
    if ($Framework -eq 'net10.0' -and ($sdk -notmatch '^(10|[1-9][0-9]+)\.')) {
        throw '正式发布需要 .NET 10 或更高版本的 SDK。可用 -Dotnet 指定 dotnet.exe。'
    }

    # Each release gets its own folder so an older native DLL cannot contaminate the package.
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
    $output_path = Join-Path $project_root "artifacts\release\VisionStation-$Framework-win-x64-$stamp"
    $arguments = @('publish', 'src/Vision.Desktop/Vision.Desktop.csproj', '-c', 'Release',
        '-r', 'win-x64', '--self-contained', 'true', '-o', $output_path,
        '-m:1', '-p:UseSharedCompilation=false', "-p:VisionFramework=$Framework")
    if ($RuntimeVersion) { $arguments += "-p:RuntimeFrameworkVersion=$RuntimeVersion" }
    if ($InduLinkDir) { $arguments += "-p:InduLinkDir=$InduLinkDir" }
    & $Dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw '发布失败。' }

    Copy-Item -LiteralPath 'README.md' -Destination $output_path
    $docs_path = (New-Item -Path (Join-Path $output_path 'docs') -ItemType Directory).FullName
    Copy-Item -LiteralPath 'docs/PLC-PROTOCOL.md' -Destination $docs_path
    $archive_path = $output_path + '.zip'
    Compress-Archive -LiteralPath $output_path -DestinationPath $archive_path
    Write-Host ('发布目录：' + $output_path)
    Write-Host ('ZIP：' + $archive_path)
}
finally { Pop-Location }
