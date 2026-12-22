# Tasks

## 1. Base do Terraform

- [ ] 1.1 Criar `infra/versions.tf` com versão do Terraform e dos provedores fixadas. Verificar: `terraform -chdir=infra init -backend=false` conclui.
- [ ] 1.2 Criar `infra/variables.tf` com as variáveis e `infra/terraform.tfvars.example` com nomes e valores de exemplo sem segredos. Verificar: `terraform -chdir=infra validate` passa.
- [ ] 1.3 Configurar o backend remoto de estado com bloqueio. Verificar: `terraform -chdir=infra init` conecta ao backend e o `.gitignore` cobre `*.tfstate` e `terraform.tfvars`.

## 2. Cluster Kubernetes (bloqueada pela escolha do provedor)

- [ ] 2.1 Criar o módulo `infra/modules/cluster` com cluster e rede. Verificar: `terraform -chdir=infra plan` mostra a criação do cluster sem erro.
- [ ] 2.2 Instalar o metrics-server no cluster. Verificar: após o apply, `kubectl top nodes` retorna valores.
- [ ] 2.3 Expor `cluster_endpoint` como saída. Verificar: `terraform output cluster_endpoint` retorna o endereço.

## 3. Banco de dados (bloqueada pela escolha do provedor)

- [ ] 3.1 Criar o módulo `infra/modules/banco` com instância PostgreSQL 17 em rede privada e proteção contra exclusão. Verificar: `terraform plan` mostra a instância sem IP público.
- [ ] 3.2 Expor host, porta e nome do banco como saídas, sem a senha. Verificar: `terraform output` não exibe a senha.
- [ ] 3.3 Confirmar que o cluster alcança o banco pela rede privada. Verificar: um pod de teste conecta na porta do banco com `pg_isready`.

## 4. Documentação

- [ ] 4.1 Criar `infra/README.md` com a lista de recursos, a finalidade de cada um, o custo estimado e o comando de destruição. Verificar: revisão do arquivo contra `terraform state list`.
- [ ] 4.2 Documentar o processo de criação das variáveis sensíveis. Verificar: revisão do README.
