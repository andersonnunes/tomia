# Design

## Abordagem

- **Dois workflows:** `ci.yml` roda em `pull_request` e em `push` para `main`, com jobs de build, testes unitários, testes de integração (com serviço PostgreSQL) e validação dos manifestos (`kubectl kustomize k8s` e `kubeconform`). `cd.yml` roda em `push` para `main`, depois que o CI passa.
- **Ordem no cd.yml:** `build-imagem` → `deploy-banco` (Terraform da change 13) → `deploy-app` (`kubectl apply -k k8s` com a tag do SHA). Cada job depende do anterior.
- **Tag da imagem:** `ghcr.io/<repositorio>/api:<sha>`. O `kustomization.yaml` recebe a tag por `kustomize edit set image`.
- **Aprovação manual:** o job `deploy-banco` usa um environment `producao` com revisão obrigatória, pois altera infraestrutura com custo.
- **Credenciais:** GitHub Secrets para o token do provedor de nuvem, a chave de acesso do cluster e as credenciais do banco. O pipeline não recebe segredos em pull requests de fork.

## Alternativas consideradas

- **GitLab CI:** o enunciado aceita, mas o repositório já está no GitHub. Descartado.
- **Deploy com Argo CD (GitOps):** mais robusto, mas acrescenta um componente a manter. Fica como evolução.

## Riscos

- Dependência da change 13: sem cluster e banco provisionados, o `deploy-banco` e o `deploy-app` não têm alvo. Mitigação: os jobs de deploy são condicionados à existência do secret de cluster.
- Rollout com falha: o Kubernetes mantém a versão anterior enquanto a nova não fica pronta, mas o pipeline ainda marca sucesso. Mitigação: o job `deploy-app` espera `kubectl rollout status`.
