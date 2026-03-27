param(
  [Parameter(Mandatory=$true)]
  [string]$ConnectionString
)

$ErrorActionPreference = "Stop"

Write-Host "Scaffolding Clinic DB..." -ForegroundColor Cyan

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectDir = Split-Path -Parent $projectDir

Set-Location $projectDir

dotnet tool restore | Out-Host

$outputDir = "Models/Entities/Scaffolded"
$contextDir = "Models/Data"
$contextName = "ScaffoldedClinicContext"

if (Test-Path $outputDir) {
  Write-Host "Cleaning old scaffolded entities..." -ForegroundColor Yellow
  Remove-Item -Recurse -Force $outputDir
}

Write-Host "Running dotnet ef dbcontext scaffold..." -ForegroundColor Cyan

dotnet ef dbcontext scaffold `
  "$ConnectionString" `
  Npgsql.EntityFrameworkCore.PostgreSQL `
  --context $contextName `
  --context-dir $contextDir `
  --output-dir $outputDir `
  --use-database-names `
  --no-onconfiguring `
  --force | Out-Host

Write-Host "Done. Check:" -ForegroundColor Green
Write-Host " - $outputDir"
Write-Host " - $contextDir/$contextName.cs"

