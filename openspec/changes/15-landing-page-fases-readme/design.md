# Design

## Abordagem

- **Landing page:** a seção nova entra entre "Como funciona" e "API", com a mesma estrutura visual das seções existentes (tokens de cor, tipografia e cartões já usados em `docs/index.html`). Ela recebe um `id="evolucao"` e um item no menu de navegação, para cumprir a regra de navegação sem placeholders.
- **Status das fases:** a Fase 1 é marcada como concluída, com as changes 00 a 09 agrupadas por tema. A Fase 2 é marcada como em andamento, com um item por change (10 a 15), e cada item traz um rótulo de status (pendente, em andamento ou concluído). Os status são escritos à mão, sem script, para não depender de leitura do OpenSpec pelo front-end.
- **Meta description:** texto curto mencionando a Fase 1 entregue e a Fase 2 em andamento.
- **README:** a seção "Planejamento" passa a ter duas listas numeradas, Fase 1 (00 a 09) e Fase 2 (10 a 15). Acrescentam-se as seções de arquitetura, deploy em Kubernetes, Terraform e collection de APIs, que serão preenchidas conforme as changes 10 a 14 forem concluídas.

## Decisões

- O conteúdo da landing page é atualizado no mesmo commit em que a change for arquivada, para que o status não fique à frente do código.
- Os 09 changes da Fase 1 incluem qualidade e segurança (06 a 09). Esta change mantém essa separação, a confirmar com o usuário.

## Riscos

- Status desatualizado após uma change ser concluída. Mitigação: a tarefa final de cada change Fase 2 inclui a atualização do item correspondente.
