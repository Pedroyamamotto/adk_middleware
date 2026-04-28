param(
    [string]$ServiceName = "CardOpsLocalAgent",
    [string]$ExePath = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($ExePath)) {
    $ExePath = Join-Path $PSScriptRoot "dist\win-x86\CardOpsLocalAgent.exe"
}

if (-not (Test-Path $ExePath)) {
    throw "Executavel nao encontrado em: $ExePath"
}

if (Get-Service -Name $ServiceName -ErrorAction SilentlyContinue) {
    Write-Host "Servico existente encontrado. Removendo..." -ForegroundColor Yellow
    sc.exe stop $ServiceName | Out-Null
    sc.exe delete $ServiceName | Out-Null
}

Write-Host "Criando servico $ServiceName ..." -ForegroundColor Cyan
sc.exe create $ServiceName binPath= '"'"$ExePath"'"' start= auto | Out-Null
sc.exe description $ServiceName "Agente local de operacoes de cartao RFID" | Out-Null

Write-Host "Iniciando servico..." -ForegroundColor Cyan
sc.exe start $ServiceName | Out-Null

Write-Host "Servico instalado e iniciado com sucesso." -ForegroundColor Green
