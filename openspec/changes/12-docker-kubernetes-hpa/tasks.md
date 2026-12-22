# Tasks

## 1. Imagem e compose

- [ ] 1.1 Revisar `backend/Dockerfile` contra o estado atual e registrar o que foi mantido e o que foi ajustado. Verificar: `docker build ./backend` conclui e `docker run` executa como usuário não-root.
- [ ] 1.2 Revisar `docker-compose.yml` para confirmar que os nomes das variáveis batem com os do Secret do Kubernetes. Verificar: `docker compose config` sem variáveis falha indicando a ausente.

## 2. Endpoint de vivacidade

- [ ] 2.1 Acrescentar `/health/live` que responde 200 sem consultar o banco. Verificar: teste de integração responde 200 com o banco parado.
- [ ] 2.2 Confirmar que `/health` continua respondendo 503 sem banco. Verificar: teste de integração existente passa.

## 3. Manifestos

- [ ] 3.1 Criar `k8s/namespace.yaml`, `k8s/configmap.yaml` e `k8s/service.yaml`. Verificar: `kubectl apply --dry-run=client -k k8s` sem erro.
- [ ] 3.2 Criar `k8s/secret.example.yaml` com placeholders para todas as credenciais. Verificar: revisão confirma que não há valor real no arquivo.
- [ ] 3.3 Criar `k8s/deployment.yaml` com `requests`, `limits`, sonda de prontidão em `/health` e sonda de vivacidade em `/health/live`. Verificar: `kubeconform` valida o arquivo renderizado.
- [ ] 3.4 Criar `k8s/hpa.yaml` com `autoscaling/v2`, metas de CPU e de memória, mínimo 2 e máximo 5. Verificar: `kubeconform` valida e o arquivo tem as duas métricas.
- [ ] 3.5 Criar `k8s/kustomization.yaml` agregando os manifestos. Verificar: `kubectl kustomize k8s` renderiza sem erro.

## 4. Validação em cluster local

- [ ] 4.1 Subir um cluster local (kind ou k3d) com metrics-server, aplicar os manifestos e confirmar que os pods ficam prontos. Verificar: `kubectl get pods` mostra pods em `Running` e `Ready`.
- [ ] 4.2 Gerar carga de CPU e confirmar que o HPA aumenta as réplicas. Verificar: `kubectl get hpa` mostra aumento de réplicas durante a carga.

## 5. Documentação

- [ ] 5.1 Documentar no README a aplicação dos manifestos e a criação do Secret real. Verificar: revisão do README.
