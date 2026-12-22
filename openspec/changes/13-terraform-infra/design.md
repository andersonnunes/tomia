# Design

## Decisões em aberto

- **Provedor de nuvem:** não definido. Opções comuns para um trabalho de faculdade são um provedor com cluster gerenciado e banco gerenciado (por exemplo, AWS, Azure ou Google Cloud) ou um cluster local (kind) com banco em contêiner. A escolha altera os módulos. As tarefas 2 e 3 ficam bloqueadas até essa decisão.
- **Banco:** a recomendação é um banco gerenciado pelo provedor, provisionado pelo Terraform, em vez de um StatefulSet no cluster. Um banco gerenciado já traz backup e volume persistente, e o cluster só recebe a string de conexão pelo Secret da change 12.

## Abordagem

- **Estrutura:** `infra/` com `versions.tf` (provedores fixados), `variables.tf`, `main.tf` chamando módulos `cluster` e `banco`, e `outputs.tf`.
- **Entradas sensíveis:** senha do banco e credenciais do provedor vêm de variáveis de ambiente (`TF_VAR_*`) ou do cofre do provedor de CI, nunca de `terraform.tfvars` versionado. Um `terraform.tfvars.example` documenta os nomes.
- **Estado:** backend remoto com bloqueio (no caso de nuvem, um bucket com lock; no caso local, backend `local` aceito apenas para o trabalho acadêmico e registrado como limitação).
- **Rede:** o banco fica numa rede privada acessível pelo cluster, sem IP público.
- **Métricas:** o componente metrics-server é instalado pelo Terraform via provedor Helm ou manifesto, pois o HPA da change 12 depende dele.
- **Saídas:** `cluster_endpoint`, `banco_host`, `banco_porta` e `banco_nome`. A senha não é saída.

## Riscos

- Custo de nuvem: recursos ociosos geram cobrança. Mitigação: a documentação traz o comando de destruição e o custo estimado de cada recurso.
- Destruição acidental do banco: mitigação com proteção contra exclusão no módulo do banco.
