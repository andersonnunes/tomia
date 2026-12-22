# Proposal

## Why

O enunciado da Fase 2 exige infraestrutura como código: scripts Terraform para o cluster Kubernetes e para o banco de dados, com documentação dos recursos criados. Hoje não há nenhum arquivo `*.tf` no repositório, e a pasta `/infra` não existe.

## What Changes

- Criar `/infra` com módulos Terraform para o cluster Kubernetes e para o banco PostgreSQL.
- Definir variáveis sensíveis como entradas, sem valores no repositório.
- Configurar backend remoto de estado.
- Documentar em `infra/README.md` cada recurso criado, sua finalidade e custo estimado.

## Capabilities

### New Capabilities
- `provisionamento-infra`: provisionamento do cluster Kubernetes e do banco de dados por Terraform, com estado remoto e recursos documentados.

### Modified Capabilities
- Nenhuma.

## Impact

- Novos arquivos: `infra/` com `main.tf`, `variables.tf`, `outputs.tf`, `versions.tf` e os módulos.
- Pendência: o provedor de nuvem não está definido no enunciado nem no repositório. Esta change depende dessa escolha antes da tarefa 2.
- Saídas (`outputs`) do banco e do cluster são usadas pelo pipeline da change 14 e pelo Secret da change 12.
