# CardOpsCloudApi

API publica para integracao com PMS (ex.: Desbravador) usando fluxo assincrono e persistencia no Supabase (PostgreSQL).

## Endpoints

- POST /operations/issue
- POST /operations/extend
- POST /operations/checkout
- GET /operations/{operationId}
- POST /agent/heartbeat
- GET /agent/next?agentId=...&hotelId=...
- POST /agent/operations/{operationId}/result
- GET /health

## Headers de seguranca

- Integracao PMS: x-api-key
- Agente local: x-agent-key

## Configuracao

Voce pode configurar por appsettings.json ou por arquivo .env.

### Opcao recomendada: .env

1. Copie [CardOpsCloudApi/.env.example](.env.example) para `.env`.
2. Preencha:

- `SUPABASE_CONNECTION_STRING`
- `INTEGRATION_API_KEY`
- `AGENT_API_KEY`

### Opcao alternativa: appsettings.json

- ConnectionStrings:Supabase
- ApiSecurity:IntegrationApiKey
- ApiSecurity:AgentApiKey

A API cria as tabelas automaticamente ao subir (Database.EnsureCreated).

## Supabase: criacao das tabelas

No SQL Editor do Supabase, execute nesta ordem:

1. [CardOpsCloudApi/supabase/001_schema.sql](supabase/001_schema.sql)
2. [CardOpsCloudApi/supabase/002_retention_15_days.sql](supabase/002_retention_15_days.sql)
3. [CardOpsCloudApi/supabase/003_rls_notes.sql](supabase/003_rls_notes.sql)

## Retencao de 15 dias

O script `002_retention_15_days.sql`:

1. cria a funcao `cleanup_cardops_old_data(15)`
2. remove operacoes antigas com status completed, failed ou expired
3. remove agentes muito antigos
4. agenda limpeza diaria as 03:15 usando `pg_cron`

Isso reduz consumo no plano free do Supabase.

## Execucao

1. dotnet restore
2. dotnet run

## Exemplo de issue

POST /operations/issue
Header: x-api-key: CHANGE_ME_DESBRAVADOR_KEY

{
  "requestId": "req-20260423-0001",
  "room": "1.1.102",
  "checkin": "2026-04-23T14:00:00Z",
  "checkout": "2026-04-25T12:00:00Z",
  "hotelId": "hotel-001"
}

Retorno:

{
  "status": "accepted",
  "operationId": "GUID"
}
