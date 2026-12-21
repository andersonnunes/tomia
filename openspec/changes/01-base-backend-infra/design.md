# Design

## Context

Projeto `tomia` sem código. O enunciado exige back-end monolítico em camadas, justificativa do banco, API REST documentada, Dockerfile, docker-compose e cobertura mínima de 80% nos domínios críticos. Motivação em `proposal.md`.

## Goals / Non-Goals

**Goals:**
- Estrutura em camadas que isole o domínio (agregados Emprestimo, Exemplar, Reserva e Leitor) de HTTP e de banco.
- Um comando sobe aplicação e banco.
- Base de testes e de cobertura pronta para as demais changes.

**Non-Goals:**
- Regras de negócio de qualquer agregado (ficam nas changes de domínio).
- Autenticação (fica em `02-autenticacao-jwt-admin`).
- Deploy em nuvem, CI/CD e observabilidade além da rota de saúde.

## Decisions

**Arquitetura em camadas, monolito.** Pacotes `api`, `application`, `domain` e `infrastructure`. O domínio não importa nada das demais camadas. Alternativa rejeitada: arquitetura hexagonal completa, mais cerimônia do que um MVP monolítico pede.

**PostgreSQL como banco.** Justificativa: os agregados têm relacionamentos e integridade referencial (Exemplar pertence a Livro; Emprestimo referencia Leitor e Exemplar; Reserva referencia Livro e Leitor). Transações e bloqueio de linha (`SELECT ... FOR UPDATE`) evitam que dois leitores peguem o mesmo exemplar disponível, o que é o risco central do fluxo de empréstimo. Imagem oficial no Docker é simples de orquestrar.
- Alternativa: SQLite. Mais simples, mas concorrência de escrita limitada e arquivo dentro do contêiner de aplicação.
- Alternativa: MongoDB. Rejeitada: os agregados são relacionais e a consistência de estoque é mais simples em transação SQL.

**Documentação gerada a partir do código.** OpenAPI gerado pelo ASP.NET Core (`Microsoft.AspNetCore.OpenApi`), exposto em Swagger UI. Evita documentação manual desatualizada.

**Migrações versionadas.** Esquema criado e alterado por migrações, não por `create_all` em tempo de execução, para que o banco do contêiner seja reproduzível.

**Dockerfile multi-stage e docker-compose com volume nomeado.** Imagem de execução enxuta; dados do banco em volume para sobreviver a `down`/`up`.

**Stack .NET.** ASP.NET Core Web API no .NET 11 com C# 15, com Entity Framework Core e o provedor Npgsql para PostgreSQL. Projetos da solução por camada: `Api`, `Application`, `Domain` e `Infrastructure`, com `Domain` sem referências a EF Core nem ASP.NET. Alternativa: manter a linguagem em aberto; descartada para evitar uma decisão de stack na implementação.

## Risks / Trade-offs

- [Escolha de framework prematura trava a estrutura] → Manter as camadas independentes de framework no domínio; a escolha afeta só `api` e `infrastructure`.
- [Cobertura de 80% pode ser medida em código de infraestrutura e distorcer o número] → Medir cobertura apenas no pacote `domain` e `application`, conforme o enunciado fala em "domínios críticos".
- [.NET 11 é versão STS, com suporte mais curto que um LTS (o LTS mais recente é o .NET 10)] → Planejar a migração para a próxima versão antes do fim do suporte; a troca afeta o TargetFramework e as imagens Docker.
- [Diferença entre ambiente local e contêiner] → Testes de integração rodam contra PostgreSQL real, não banco em memória.
