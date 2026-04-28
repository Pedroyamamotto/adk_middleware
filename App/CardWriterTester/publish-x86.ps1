$ErrorActionPreference = "Stop"

$projectDir = $PSScriptRoot
$outDir = Join-Path $projectDir "dist\CardWriterTester-win-x86"

if (Test-Path $outDir) {
    Remove-Item $outDir -Recurse -Force
}

Write-Host "Publicando CardWriterTester (win-x86)..." -ForegroundColor Cyan
Set-Location $projectDir

dotnet publish .\CardWriterTester.csproj -c Release -r win-x86 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true -o $outDir

Write-Host "" 
Write-Host "Publicacao concluida em:" -ForegroundColor Green
Write-Host $outDir -ForegroundColor Green
Write-Host "" 
Write-Host "IMPORTANTE:" -ForegroundColor Yellow
Write-Host "1) Copie LockSDK.dll para esta mesma pasta do exe." -ForegroundColor Yellow
Write-Host "2) Execute CardWriterTester.exe e siga os prompts." -ForegroundColor Yellow
