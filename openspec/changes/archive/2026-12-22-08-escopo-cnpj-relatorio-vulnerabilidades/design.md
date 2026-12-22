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

**Ferramentas de análise (definidas após a confirmação de que o enunciado exige SAST):**
- **SAST (principal):** Semgrep com o conjunto de regras `p/csharp`, executado sobre `backend/src`. Analisa o código-fonte, que é o alvo do requisito.
- **Dependências (complementar):** `dotnet list backend/Tomia.slnx package --vulnerable --include-transitive`. Vem com o SDK já usado pelo Dockerfile e cobre pacotes NuGet, inclusive transitivos.
- **Imagem Docker (complementar):** Trivy sobre a imagem construída a partir de `backend/Dockerfile`, para analisar pacotes do sistema operacional da imagem base e as dependências .NET publicadas.
- Limitação do Semgrep: por padrão ele ignora os arquivos de teste, então os testes não são analisados.

**Formato do relatório:** arquivo Markdown em `docs/`, com cabeçalho (ferramenta, commit analisado, data), tabela de achados (pacote, versão, severidade, tratamento) e seção de aceitação de risco com justificativa.

**Escopo de documento de identificação:** o requisito é adicionado como `ADDED` em `cadastro-leitores`, sem alterar os requisitos existentes.

## Risks / Trade-offs

- [Escopo insuficiente: o enunciado pode exigir SAST, e `dotnet list package` não cobre isso] → confirmar a ferramenta com o enunciado oficial antes da implementação. Se for necessário SAST, trocar a ferramenta sem mudar os requisitos da spec.
- [Relatório desatualizado após novas dependências] → o relatório registra o commit analisado, e a seção de cabeçalho deixa claro a que versão se refere.

## Migration Plan

Não se aplica. Nenhuma mudança de comportamento em produção.

## Open Questions

- Resposta (tarefa 1.1): confirmado no enunciado oficial da Fase 1 que o documento de identificação do leitor é somente CPF. CNPJ fica fora do escopo do cadastro de leitores.
- Resposta: o enunciado oficial da Fase 1 exige análise estática do código (SAST). A ferramenta SAST foi adicionada em Decisions e a análise de dependências ficou como complementar.
