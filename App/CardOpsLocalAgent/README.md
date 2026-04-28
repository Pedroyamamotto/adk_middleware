# CardOpsLocalAgent

Agente local para executar operacoes de cartao no gravador RFID via SDK.
Roda como servico Windows e processa operacoes pendentes da API publica.

## Funcoes

- Heartbeat para API publica
- Polling de operacao pendente
- Execucao local (issue, extend, checkout)
- Envio de resultado para API

## Configuracao

Preencher appsettings.json:

- Agent:BaseUrl
- Agent:AgentApiKey
- Agent:AgentId
- Agent:HotelId
- Sdk:LockType
- Sdk:IssueFlags
- Sdk:WaitMs
- Sdk:MasterCardNumber
- Sdk:MasterProjectCode
- Sdk:MasterSector

## Dependencias locais

Colocar na mesma pasta do executavel do agente:

- LockSDK.dll
- DLLs dependentes do fabricante (Rf_Rw.dll, RC500USB.dll, etc.)

## Instalar como servico

1. Publicar:
   dotnet publish -c Release -r win-x86 --self-contained true -o .\dist\win-x86
2. Executar script install-service.ps1 como administrador.
