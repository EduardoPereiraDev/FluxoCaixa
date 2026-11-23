# Fluxo de Caixa

Implementação objetiva do desafio descrito na proposta técnica.

## Componentes

- `Lancamentos.Api` registra e consulta lançamentos. O lançamento e seu evento são gravados na mesma transação (Transactional Outbox).
- `Consolidacao.Api` consome eventos do RabbitMQ e mantém o consolidado diário. A tabela `EventosProcessados` torna o consumo idempotente.
- SQL Server possui armazenamento separado para cada serviço. `sql/01-init.sql` cria bancos, tabelas e índices.

## Executar

1. `docker compose up -d sqlserver rabbitmq`
2. Execute `sql/01-init.sql` no SQL Server (por exemplo: `sqlcmd -S localhost,1433 -U sa -P Your_password123 -i sql/01-init.sql`).
3. `dotnet run --project Lancamentos.Api --urls http://localhost:8081`
4. `dotnet run --project Consolidacao.Api --urls http://localhost:8082`

Swagger: `http://localhost:8081/swagger` e `http://localhost:8082/swagger`.

## Testes

`dotnet test`

O teste de carga opcional está em `tests/load.js` e atende ao cenário de 50 requisições/segundo com limite de 5% de falhas.
