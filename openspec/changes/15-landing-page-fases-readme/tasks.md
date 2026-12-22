# Tasks

## 1. Landing page

- [ ] 1.1 Acrescentar a seção `#evolucao` entre "Como funciona" e "API", com os blocos Fase 1 e Fase 2. Verificar: abrir `docs/index.html` no navegador mostra a seção com os dois blocos.
- [ ] 1.2 Acrescentar o item "Evolução" ao menu de navegação, apontando para `#evolucao`. Verificar: o clique rola até a seção.
- [ ] 1.3 Atualizar a meta description do `<head>`. Verificar: `grep -n "meta name=\"description\"" docs/index.html` mostra o texto novo.
- [ ] 1.4 Conferir que a seção funciona no tema claro e escuro e com `prefers-reduced-motion`. Verificar: alternância manual de tema e revisão visual.

## 2. README

- [ ] 2.1 Reescrever a seção "Planejamento" em duas listas, Fase 1 (00 a 09) e Fase 2 (10 a 15). Verificar: os nomes batem com `openspec/changes/archive` e com os diretórios de change.
- [ ] 2.2 Acrescentar a seção de arquitetura com as camadas e a regra de dependência. Verificar: revisão contra o resultado da change 10.
- [ ] 2.3 Acrescentar as seções de deploy em Kubernetes e de provisionamento com Terraform, com link para `k8s/` e `infra/`. Verificar: os links apontam para pastas existentes.
- [ ] 2.4 Acrescentar o link da collection de APIs. Verificar: o link abre a collection. Depende da change 11.

## 3. Fechamento

- [ ] 3.1 Atualizar o status da Fase 2 na landing page a cada change arquivada. Verificar: o status na página bate com as changes arquivadas.
