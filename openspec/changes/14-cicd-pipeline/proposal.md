# Proposal

## Why

O enunciado da Fase 2 exige um pipeline CI/CD com build, testes, build da imagem, deploy do banco, deploy da aplicação e aplicação dos manifestos no cluster. O repositório não tem nenhum workflow de automação hoje.

## What Changes

- Criar workflows no GitHub Actions (`.github/workflows/`) para integração contínua e entrega contínua.
- Integração contínua: build e testes unitários e de integração em todo pull request.
- Entrega contínua: a partir da `main`, build e publicação da imagem com tag do commit, aplicação do Terraform para o banco, deploy da aplicação com `kubectl apply -k k8s`.
- Segredos de provedor e de cluster vêm de GitHub Secrets, nunca do repositório.

## Capabilities

### New Capabilities
- `pipeline-entrega`: integração contínua com testes e entrega contínua da imagem, do banco e da aplicação no cluster.

### Modified Capabilities
- Nenhuma.

## Impact

- Novos arquivos: `.github/workflows/ci.yml` e `.github/workflows/cd.yml`.
- Dependências externas: registro de imagens (GHCR), provedor de nuvem definido na change 13, cluster provisionado.
- Premissa: o pipeline usa GitHub Actions, já que o repositório está hospedado no GitHub.
