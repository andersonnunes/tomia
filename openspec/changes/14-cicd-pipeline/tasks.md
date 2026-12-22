# Tasks

## 1. Integração contínua

- [ ] 1.1 Criar `.github/workflows/ci.yml` com build do `Tomia.slnx` em `pull_request` e `push` para `main`. Verificar: o workflow roda no GitHub e passa no build.
- [ ] 1.2 Acrescentar o job de testes unitários. Verificar: o job falha quando um teste unitário é quebrado de propósito em branch de teste.
- [ ] 1.3 Acrescentar o job de testes de integração com serviço PostgreSQL 17. Verificar: o job passa com o banco de serviço.
- [ ] 1.4 Acrescentar o job de validação dos manifestos com `kubectl kustomize` e `kubeconform`. Verificar: o job falha com um manifesto inválido de teste.

## 2. Imagem

- [ ] 2.1 Acrescentar ao `cd.yml` o job de build e publicação da imagem no GHCR com tag do SHA, após o CI. Verificar: a imagem aparece no registro com a tag do commit.
- [ ] 2.2 Garantir que nenhuma imagem é publicada quando o CI falha. Verificar: `needs` do job aponta para o CI.

## 3. Deploy

- [ ] 3.1 Acrescentar o job `deploy-banco` com `terraform apply` em `infra/`, protegido pelo environment `producao`. Verificar: o job pede aprovação manual antes de executar.
- [ ] 3.2 Acrescentar o job `deploy-app` que aplica `kubectl apply -k k8s` com a tag do SHA e executa `kubectl rollout status`. Verificar: após o deploy, `kubectl get deploy` mostra a imagem com o SHA.
- [ ] 3.3 Garantir que `deploy-app` não roda se `deploy-banco` falhar. Verificar: `needs` encadeado; simular falha e confirmar que o job não inicia.

## 4. Segredos e segurança

- [ ] 4.1 Cadastrar os GitHub Secrets necessários e documentar os nomes no README. Verificar: revisão do README e do workflow.
- [ ] 4.2 Confirmar que pull requests de fork não recebem segredos. Verificar: revisão do gatilho e do `if` dos jobs de deploy.

## 5. Documentação

- [ ] 5.1 Documentar o pipeline no README, com o fluxo e os pré-requisitos. Verificar: revisão do README.
