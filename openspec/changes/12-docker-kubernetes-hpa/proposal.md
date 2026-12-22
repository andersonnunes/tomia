# Proposal

## Why

O enunciado da Fase 2 exige Dockerfile e docker-compose revisados, manifestos Kubernetes com Deployments, Services, ConfigMaps e Secrets, e Horizontal Pod Autoscaler por CPU e memória. Hoje o repositório tem `backend/Dockerfile` e `docker-compose.yml` para desenvolvimento, mas não há pasta `/k8s`.

## What Changes

- Revisar `backend/Dockerfile` (camadas, execução sem root, sondas de saúde) e `docker-compose.yml` de desenvolvimento.
- Criar `/k8s` com Namespace, Deployment e Service da API, ConfigMap com configuração não sensível e Secret com modelo de credenciais, sem valores reais.
- Criar HPA `autoscaling/v2` com metas de CPU e de memória.
- Acrescentar um endpoint de liveness que verifica apenas o processo, para que a indisponibilidade do banco não reinicie os pods.

## Capabilities

### New Capabilities
- `implantacao-kubernetes`: manifestos, configuração separada em ConfigMap e Secret, sondas e escalonamento automático da API.

### Modified Capabilities
- Nenhuma. `infraestrutura-api` continua valendo para a imagem e para o compose; esta change só acrescenta a implantação em cluster.

## Impact

- Novos arquivos: `k8s/` com os manifestos e um `kustomization.yaml`.
- Código: um endpoint de liveness em `backend/src/Api/Saude`.
- Imagem: possíveis ajustes no `backend/Dockerfile`.
- Premissa: o banco não roda dentro do cluster nesta change; a string de conexão chega por Secret. O provisionamento do banco fica na change 13.
