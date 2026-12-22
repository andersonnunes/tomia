# Proposal

## Why

O enunciado da Fase 1 exige documentação DDD com Event Storming completo dos fluxos, diagramas e linguagem ubíqua. Hoje o repositório tem os agregados no código, mas nenhum registro do modelo: os eventos de domínio, as políticas, os hot spots e o glossário existem só na cabeça do time e nas specs de cada change. Sem isso, a entrega da fase fica incompleta e a linguagem usada nas specs (por exemplo, "Reservado" no exemplar e "Atendida" na reserva) não tem uma definição única.

## What Changes

- Criação de documentação DDD versionada em `ddd/` (fora de `docs/`, que é publicada pelo GitHub Pages), em Markdown com diagramas Mermaid, com:
  - Event Storming dos quatro fluxos: cadastros, empréstimo, devolução e reserva. Inclui comandos, eventos, políticas, atores e hot spots, com a expiração de reserva por reavaliação preguiçosa registrada como hot spot.
  - Diagramas de agregados e de contexto, com os agregados Emprestimo e Exemplar como núcleo, conforme o enunciado, e os demais (Livro, Leitor, Reserva) com suas fronteiras.
  - Glossário de linguagem ubíqua, com os termos do código, e a resolução das ambiguidades identificadas (por exemplo, "Reservado" no exemplar e "Atendida" na reserva).
- Atualização do `README.md` com link para a documentação DDD.
- Quadro no Miro é opcional e fica fora do escopo desta change. Se for feito depois, o Markdown continua como fonte.

## Capabilities

### New Capabilities
- Nenhuma. A change documenta o comportamento já especificado nas changes 01 a 05 e não cria nem altera requisitos.

### Modified Capabilities
- Nenhuma.

Como nenhum requisito muda, a change declara `skip_specs: true` em `.openspec.yaml`.

## Impact

- Arquivos novos em `ddd/`. Nenhum código de `backend/` é alterado.
- `README.md`: uma seção com link para a documentação.
- Nenhuma dependência nova. Os diagramas usam Mermaid, renderizado pelo GitHub, sem ferramenta externa.
- Depende das changes 01 a 05 já arquivadas, porque a documentação descreve o comportamento que elas implementaram.
