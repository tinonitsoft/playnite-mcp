# Builds the plugin and copies it into the local Playnite Extensions folder.
# Playnite must be restarted afterwards to pick up the new build.
param([string]$Configuration = 'Debug')

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\src\PlayniteMcp\PlayniteMcp.csproj'
$target = Join-Path $env:APPDATA 'Playnite\Extensions\PlayniteMcp'

dotnet build $project -c $Configuration
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$output = Join-Path $PSScriptRoot "..\src\PlayniteMcp\bin\$Configuration"
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item (Join-Path $output '*') $target -Recurse -Force
Write-Host "Deployed to $target"
