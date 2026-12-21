# Design

## Context

Exemplar e Leitor vêm de `03-catalogo-livros-leitores`; a proteção administrativa vem de `02-autenticacao-jwt-admin`; a camada e o PostgreSQL vêm de `01-base-backend-infra`. Esta change cria o agregado Emprestimo. Motivação em `proposal.md`.

## Goals / Non-Goals

**Goals:**
- Impedir dupla reserva de um exemplar em concorrência.
- Status correto sem depender de job de fundo.
- Consulta do leitor sem expor dados de outros leitores.

**Non-Goals:**
- Multa por atraso (o status é registrado, a multa não).
- Notificação de vencimento.
- Reserva e fila (fica em `05-reserva-livros`).

## Decisions

**Empréstimo como agregado próprio que referencia Exemplar por identificador.** Alternativa rejeitada: o Emprestimo carregar o Exemplar inteiro, porque misturaria o ciclo de vida dos dois. A transição de disponibilidade passa pelo método do Exemplar, chamado pelo caso de uso dentro de uma transação.

**Concorrência com bloqueio de linha.** O empréstimo lê o Exemplar com `SELECT ... FOR UPDATE` dentro da mesma transação que cria o Emprestimo. Duas requisições simultâneas para o mesmo exemplar: a segunda espera e recebe 409. Alternativa: otimismo com coluna de versão, que também funciona, mas devolve conflito só no commit.

**Status atrasado calculado na leitura.** O status persistido é apenas `ativo` ou `devolvido`; `atrasado` é derivado de `data_prevista < hoje` quando `ativo`. Evita job diário e não há janela em que o status fique errado. Trade-off: filtrar por atrasado exige a condição de data na consulta.

**Premissa: prazo de 14 dias e limite de 3 empréstimos ativos por leitor.** O enunciado não define. Ambos são constantes de configuração, não valores fixos no código. Precisam de confirmação; se o professor não definir, ficam como padrão documentado.

**Premissa: pendência é ter empréstimo atrasado.** O enunciado não define pendência. Decisão: um leitor com empréstimo em status `atrasado` não pode pegar novo empréstimo (422). Empréstimo ativo dentro do prazo não é pendência; ele já conta para o limite. Configurável junto com prazo e limite se o professor definir outra regra.

**Premissa: sem multa.** O enunciado não cobra multa; o status atrasado é só informativo.

**Consulta do leitor identificada por CPF, sem autenticação.** O enunciado pede consulta do cliente via API. A consulta devolve apenas empréstimos do CPF informado. Risco de enumeração de CPF: aceito no MVP, registrado como limitação. Alternativa: token de leitor, mais complexo do que o escopo justifica.

**Tempo médio calculado por consulta agregada.** `AVG(devolucao - emprestimo)` sobre empréstimos devolvidos no período. Sem tabela de estatística.

## Risks / Trade-offs

- [Consulta por CPF permite enumerar leitores] → Resposta mínima (só empréstimos, sem nome nem CPF completo); limitação registrada no README.
- [Lock de linha reduz throughput em um exemplar muito disputado] → Aceitável para biblioteca; a contenção é por exemplar, não global.
- [Premissas de prazo e limite podem não ser as do professor] → Configuráveis; a mudança não exige alteração de código.
- [Status atrasado derivado pode divergir de relatórios externos] → Documentar que a data de referência é a data do servidor.
