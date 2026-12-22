# Design

## Context

O back-end é um projeto .NET 11 com camadas `Api`, `Application`, `Domain` e `Infrastructure` em `backend/src`, e testes em `backend/tests`. O `backend/Dockerfile` usa a imagem `mcr.microsoft.com/dotnet/sdk:11.0`. Não há pasta `.github` nem pipeline de CI. Não há relatório de vulnerabilidades no repositório. Ver proposal.md, seção "Why".

O cadastro de leitores já valida CPF com dígito verificador (`backend/src/Domain/Catalogo/Cpf.cs`). Nenhuma alteração de código de validação é necessária para registrar a decisão de escopo sobre CNPJ.

## Goals / Non-Goals

**Goals:**
- Registrar CNPJ como fora do escopo do cadastro de leitores, por meio de requisito de spec.
- Produzir um relatório de análise de vulnerabilidades do código, versionado no repositório.

**Non-Goals:**
- Corrigir vulnerabilidades encontradas pela análise. Cada achado será registrado com tratamento, mas a correção pode ser uma change própria.
- Configurar pipeline de CI para execução contínua do scan.
- Implementar validação de CNPJ.

## Decisions

**Ferramenta de análise (padrão proposto, a confirmar):** `dotnet list package --vulnerable --include-transitive`, executado sobre a solução `backend/Tomia.slnx`.
- Motivo: vem com o SDK já usado pelo Dockerfile, não adiciona dependência e cobre pacotes NuGet, inclusive transitivos.
- Alternativa: um scanner externo de código (por exemplo, Semgrep) ou de imagem (por exemplo, Trivy). Cobrem mais tipos de problema, mas exigem instalação e decisão de ferramenta que o enunciado não fixa.
- Limitação: o comando analisa dependências, não o código-fonte. Se o enunciado exigir análise estática do código (SAST), esta decisão precisa ser revista.

**Formato do relatório:** arquivo Markdown em `docs/`, com cabeçalho (ferramenta, commit analisado, data), tabela de achados (pacote, versão, severidade, tratamento) e seção de aceitação de risco com justificativa.

**Escopo de documento de identificação:** o requisito é adicionado como `ADDED` em `cadastro-leitores`, sem alterar os requisitos existentes.

## Risks / Trade-offs

- [Escopo insuficiente: o enunciado pode exigir SAST, e `dotnet list package` não cobre isso] → confirmar a ferramenta com o enunciado oficial antes da implementação. Se for necessário SAST, trocar a ferramenta sem mudar os requisitos da spec.
- [Relatório desatualizado após novas dependências] → o relatório registra o commit analisado, e a seção de cabeçalho deixa claro a que versão se refere.

## Migration Plan

Não se aplica. Nenhuma mudança de comportamento em produção.

## Open Questions

- O enunciado oficial da Fase 1 exige análise estática do código (SAST), ou basta uma análise de vulnerabilidades de dependências? A resposta define a ferramenta e pode alterar as tarefas.
