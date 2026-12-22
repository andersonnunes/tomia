# Proposal

## Why

A landing page e o README listam o escopo do projeto como um planejamento único. Com a Fase 2 em andamento, o leitor não consegue distinguir o que já foi entregue na Fase 1 do que está previsto para a Fase 2. Isso também cobre o requisito do enunciado de um README atualizado com arquitetura, execução local, deploy em Kubernetes, provisionamento com Terraform e o link da collection de APIs.

## What Changes

- Acrescentar à landing page (`docs/index.html`) uma seção "Evolução do projeto" com dois blocos: Fase 1 (entregue) e Fase 2 (em andamento), cada um com seu status.
- Atualizar a meta description do `<head>` para mencionar as duas fases.
- Atualizar o README: a seção de planejamento passa a listar as changes da Fase 1 e da Fase 2, e ganha as seções de arquitetura, deploy em Kubernetes, provisionamento com Terraform e link da collection.

## Capabilities

### New Capabilities
- Nenhuma.

### Modified Capabilities
- `landing-page`: acrescentar o requisito de apresentação da evolução por fase.

## Impact

- Arquivos: `docs/index.html`, `README.md`.
- Sem build: a landing page continua estática, publicada no GitHub Pages.
- Dependência: o link da collection de APIs depende da change 11, que cria os endpoints novos.
