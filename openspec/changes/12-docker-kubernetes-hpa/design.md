# Design

## Abordagem

- **Organização:** pasta `k8s/` na raiz, com `kustomization.yaml` agregando `namespace.yaml`, `configmap.yaml`, `secret.example.yaml`, `deployment.yaml`, `service.yaml` e `hpa.yaml`. Um comando `kubectl apply -k k8s` aplica tudo.
- **Secret versionado como modelo:** `secret.example.yaml` traz placeholders. O Secret real é criado fora do repositório (ou pelo pipeline, na change 14, a partir de segredos do provedor de CI).
- **Imagem:** a imagem é referenciada com tag parametrizada pelo kustomize, para que o pipeline substitua pelo SHA do commit.
- **Sondas:** prontidão em `/health` (já existente, retorna 503 sem banco); vivacidade em nova rota `/health/live`, que responde 200 enquanto o processo estiver ativo.
- **Recursos:** `requests` e `limits` de CPU e memória definidos no Deployment, pois o HPA por utilização depende de `requests`.
- **HPA:** `autoscaling/v2` com metas de CPU e memória, mínimo 2 e máximo 5 réplicas como valor inicial.
- **Dockerfile:** o estado atual já usa multi-stage e usuário não-root (`USER app`). A revisão acrescenta apenas o que faltar, sem mudar a base de imagem.
- **Docker Compose de desenvolvimento:** mantido como está; a revisão confirma que as variáveis do Secret de produção têm os mesmos nomes das do compose.

## Alternativas consideradas

- **Helm em vez de Kustomize:** mais poder de template, mas acrescenta uma ferramenta para poucos manifestos. Descartada.
- **Banco dentro do cluster (StatefulSet):** simplifica a entrega, mas dados em StatefulSet exigem backup e volume persistente próprios. Adiada para a decisão da change 13.

## Riscos

- Sem `requests` de memória, o HPA por memória não atua. Mitigação: validação do manifesto no pipeline.
- Métricas de CPU e memória exigem o metrics-server no cluster. Mitigação: a change 13 provisiona o componente junto com o cluster.
