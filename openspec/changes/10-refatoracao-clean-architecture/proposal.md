# Proposal

## Why

A Fase 2 exige refatoração com Clean Code, Clean Architecture ou Arquitetura Hexagonal e testes automatizados para os fluxos críticos. O backend já está separado em projetos `Api`, `Application`, `Domain` e `Infrastructure`, mas essa separação ainda não foi auditada: não está verificado se o domínio e a aplicação dependem apenas de abstrações, nem se os fluxos críticos (empréstimo, devolução, reserva e autenticação) têm cobertura de testes proporcional ao risco.

## What Changes

- Auditar as dependências entre projetos e entre classes de `Application` e `Domain`, registrando violações em `design.md`.
- Mover as interfaces de repositório e de serviços externos para `Application` (portas), deixando as implementações em `Infrastructure` (adaptadores).
- Acrescentar testes unitários para os fluxos críticos de empréstimo, devolução, reserva e autenticação.
- Acrescentar testes de integração para os endpoints críticos, executados contra o PostgreSQL.
- Nenhum comportamento externo muda: a suíte existente passa sem alteração nas asserções.

## Capabilities

### New Capabilities
- Nenhuma. Esta change é uma refatoração interna sem mudança de comportamento observável; por isso `skip_specs: true` em `.openspec.yaml`.

### Modified Capabilities
- Nenhuma.

## Impact

- Código: `backend/src/Application`, `backend/src/Domain`, `backend/src/Infrastructure` e `backend/tests`.
- APIs, contratos HTTP, esquema do banco e variáveis de ambiente: sem alteração.
- Dependências NuGet: nenhuma nova prevista.
