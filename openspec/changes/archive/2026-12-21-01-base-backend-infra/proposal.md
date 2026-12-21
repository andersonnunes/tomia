# Proposal

## Why

O MVP do back-end da biblioteca pública precisa de uma base comum antes de qualquer fluxo de negócio: estrutura em camadas, persistência, documentação de API e execução em contêiner. Sem essa base, cada change de domínio decidiria estrutura e banco por conta própria.

## What Changes

- Estrutura monolítica em camadas (API, aplicação, domínio, infraestrutura) para o back-end.
- Persistência com o banco escolhido, com justificativa registrada no design.
- Documentação OpenAPI/Swagger das APIs RESTful expostas.
- Dockerfile da aplicação e docker-compose com a aplicação e o banco.
- README com instruções de execução, testes e arquitetura.

## Capabilities

### New Capabilities
- `infraestrutura-api`: estrutura de execução do back-end (camadas, persistência, documentação OpenAPI e execução em contêiner).

### Modified Capabilities
- Nenhuma. O projeto ainda não tem specs em `openspec/specs/`.

## Impact

- Código novo em `tomia` (sem código existente).
- Dependências: framework web, ORM ou acesso a dados, driver do banco, biblioteca de Swagger/OpenAPI, ferramenta de testes.
- Infraestrutura: `Dockerfile`, `docker-compose.yml`, `README.md`.
