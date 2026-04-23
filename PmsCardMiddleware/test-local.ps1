param(
    [string]$Room = "101",
    [string]$Checkin = "2026-04-22T14:00:00",
    [string]$Checkout = "2026-04-25T12:00:00"
)

$ErrorActionPreference = "Stop"

Write-Host "[1/3] Build do middleware..." -ForegroundColor Cyan
dotnet build | Out-Host

Write-Host "[2/3] Iniciando API em http://localhost:5000 ..." -ForegroundColor Cyan
$apiProcess = Start-Process -FilePath "dotnet" -ArgumentList "run" -WorkingDirectory $PSScriptRoot -PassThru

try {
    Start-Sleep -Seconds 3

    Write-Host "[3/3] Health check do SDK..." -ForegroundColor Cyan
    $health = Invoke-RestMethod -Uri "http://localhost:5000/card/health" -Method Get
    $health | ConvertTo-Json -Depth 5 | Out-Host

    Write-Host "Aproxime o cartão no gravador e pressione ENTER para emitir..." -ForegroundColor Yellow
    Read-Host | Out-Null

    $payload = @{
        room = $Room
        checkin = $Checkin
        checkout = $Checkout
    } | ConvertTo-Json

    $issue = Invoke-RestMethod -Uri "http://localhost:5000/card/issue" -Method Post -Body $payload -ContentType "application/json"

    Write-Host "Resultado da emissão:" -ForegroundColor Green
    $issue | ConvertTo-Json -Depth 5 | Out-Host
}
finally {
    if ($null -ne $apiProcess -and -not $apiProcess.HasExited) {
        Stop-Process -Id $apiProcess.Id -Force
    }
}
