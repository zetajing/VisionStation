param(
    [string]$Directory,
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$project_path = Join-Path $PSScriptRoot 'Inspect-Circlips\Inspect-Circlips.csproj'
$arguments = @()
if ($Directory) {
    $arguments += $Directory
}
if ($OutputDirectory) {
    # Permit selecting the source interactively with an explicit output directory.
    if (!$Directory) { $arguments += '--pick' }
    $arguments += $OutputDirectory
}

dotnet run --project $project_path -c Release -- @arguments
exit $LASTEXITCODE
