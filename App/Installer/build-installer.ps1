param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$buildRoot = Join-Path $PSScriptRoot "build"
$trayOut = Join-Path $buildRoot "tray"
$cardOut = Join-Path $buildRoot "cardwriter"
$outputDir = Join-Path $PSScriptRoot "output"

Write-Host "[1/5] Limpando pastas de build..."
Remove-Item $buildRoot -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item $outputDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $trayOut | Out-Null
New-Item -ItemType Directory $cardOut | Out-Null
New-Item -ItemType Directory $outputDir | Out-Null

Write-Host "[2/5] Publicando CardOpsTrayAgent..."
dotnet publish "$root\CardOpsTrayAgent\CardOpsTrayAgent.csproj" -c $Configuration -r win-x86 --self-contained true -o $trayOut

Write-Host "[3/5] Copiando CardWriterTester e DLLs nativas..."
Copy-Item "$root\CardWriterTester\dist\CardWriterTester-Cliente-Automatico\*" $cardOut -Recurse

Write-Host "[3.1/5] Publicando CardWriterTester atualizado (suporte a read)..."
dotnet publish "$root\CardWriterTester\CardWriterTester.csproj" -c $Configuration -r win-x86 --self-contained true -o $cardOut

Write-Host "[4/5] Verificando Inno Setup..."
$iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (-not (Test-Path $iscc)) {
    Write-Warning "Inno Setup nao encontrado em: $iscc"
    Write-Warning "Instale Inno Setup 6 e rode este script novamente para gerar o .exe instalador."
    exit 1
}

Write-Host "[5/5] Gerando instalador..."
& $iscc "$PSScriptRoot\inno\CardOpsAgentSetup.iss"

Write-Host "Instalador gerado em: $outputDir"
Get-ChildItem $outputDir
