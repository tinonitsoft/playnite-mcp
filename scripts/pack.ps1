# Builds a Release version and packs it into a .pext with Playnite's Toolbox.
# The package is written to the dist folder in the repository root.

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$project = Join-Path $root 'src\PlayniteMcp\PlayniteMcp.csproj'
$output = Join-Path $root 'src\PlayniteMcp\bin\Release'
$dist = Join-Path $root 'dist'
$toolbox = Join-Path $env:LOCALAPPDATA 'Playnite\Toolbox.exe'

# Start from an empty output folder so stale files never end up in the package.
if (Test-Path $output) { Remove-Item $output -Recurse -Force }

dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Debug symbols are not needed by users.
Get-ChildItem $output -Filter '*.pdb' | Remove-Item

New-Item -ItemType Directory -Force $dist | Out-Null
& $toolbox pack $output $dist
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Get-ChildItem $dist -Filter '*.pext' | Sort-Object LastWriteTime -Descending | Select-Object -First 1 | ForEach-Object {
    Write-Host "Package: $($_.FullName)"
}
