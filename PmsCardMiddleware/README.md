# PMS Card Middleware (RFID Mifare)

Middleware local em ASP.NET Core para integrar um PMS ao SDK do gravador de cartoes RFID utilizado em fechaduras hoteleiras.

## Visao geral da solucao

Este middleware roda no PC da recepcao e conecta:

PMS -> API local -> Middleware -> SDK -> Gravador USB -> Cartao -> Fechadura

## Objetivo principal

Permitir que o PMS:

- faca check-in
- gere automaticamente um cartao de acesso
- entregue ao hospede pronto para uso

## Componentes do sistema

### 1. PMS (externo)

- sistema do hotel
- envia dados de quarto, check-in e check-out

### 2. Middleware (este projeto)

- recebe requisicoes via API
- processa os dados
- chama o SDK da fechadura
- grava o cartao

### 3. SDK (fabricante)

Funcoes principais utilizadas:

- TP_Configuration (inicializacao)
- TP_MakeGuestCardEx2 (gravacao com timeout)
- fallback para TP_MakeGuestCardEx (compatibilidade)

Toda logica de seguranca do cartao permanece no SDK.

### 4. Gravador USB

- dispositivo fisico conectado ao PC da recepcao
- realiza escrita no cartao Mifare via SDK

## Endpoints da API

### POST /card/issue

Entrada:

```json
{
  "room": "305",
  "checkin": "2026-04-22T14:00:00",
  "checkout": "2026-04-25T12:00:00"
}
```

Sucesso:

```json
{
  "status": "success",
  "message": "Cartao gravado com sucesso",
  "cardSnr": "11223344"
}
```

Erro:

```json
{
  "status": "error",
  "message": "descricao"
}
```

### GET /card/health

Diagnostico rapido para verificar inicializacao do SDK e disponibilidade basica do dispositivo.

## Fluxo completo

1. Recepcionista realiza check-in no PMS.
2. PMS chama POST http://localhost:5000/card/issue.
3. Middleware inicializa SDK com TP_Configuration.
4. Middleware converte datas para yyyy-MM-dd HH:mm:ss.
5. Operador aproxima cartao no gravador.
6. Middleware executa TP_MakeGuestCardEx2 (ou fallback TP_MakeGuestCardEx).
7. Middleware retorna status para o PMS.

## Estrutura do projeto

- Controllers: endpoints HTTP
- Services: regras de negocio e orquestracao
- Sdk: interop nativo via DllImport
- Models: contratos de entrada e saida

## Regras importantes

Nao fazer:

- escrever direto em baixo nivel no Mifare
- ignorar o SDK do fabricante

Sempre fazer:

- usar funcoes do SDK
- tratar codigos de retorno da DLL
- manter horario sincronizado no ambiente

## Ambiente de execucao

- Windows (recepcao)
- API local em http://localhost:5000
- gravador conectado via USB
- processo em x86 para compatibilidade com DLL 32 bits

## Configuracao

Arquivo appsettings.json (ou appsettings.Development.json):

```json
"Sdk": {
  "LockType": 4,
  "IssueFlags": 0,
  "WaitMs": 5000
}
```

- LockType: tipo de fechadura/cartao definido pelo fabricante
- IssueFlags: comportamento da emissao
- WaitMs: tempo de espera para aproximacao do cartao

## Como rodar

1. Copie LockSDK.dll para a pasta de saida da API (exemplo: bin\Debug\net9.0\) ou inclua no PATH do Windows.
2. Execute dotnet run na pasta do projeto.
3. Confirme o SDK com GET /card/health.
4. Execute POST /card/issue com os dados do check-in.

## Teste rapido automatizado

Com o gravador conectado via USB:

```powershell
./test-local.ps1 -Room "101" -Checkin "2026-04-22T14:00:00" -Checkout "2026-04-25T12:00:00"
```

O script:

1. faz build
2. sobe a API
3. chama GET /card/health
4. aguarda aproximacao do cartao
5. chama POST /card/issue

## Consideracoes tecnicas

- compatibilidade: DLL 32 bits exige execucao x86
- performance: emissao deve ocorrer em cerca de 1 segundo apos aproximacao do cartao
- estabilidade: middleware deve permanecer ativo durante o turno da recepcao
