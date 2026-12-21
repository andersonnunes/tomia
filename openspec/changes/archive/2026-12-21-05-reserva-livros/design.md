# Design

## Context

Depende de `04-emprestimo-devolucao` (devolução e retirada geram empréstimo), de `03-catalogo-livros-leitores` (Exemplar, Livro e Leitor) e de `02-autenticacao-jwt-admin`. Motivação em `proposal.md`.

## Goals / Non-Goals

**Goals:**
- Fila justa por ordem de chegada, sem leitor perdendo a vez por concorrência.
- Exemplar reservado não pode ser emprestado a outro leitor.
- Expiração de reserva sem job de fundo, para ficar coerente com o status atrasado de empréstimo.

**Non-Goals:**
- Notificação ativa (e-mail, SMS, push). O status é consultável pela API.
- Prioridade por tipo de leitor ou por histórico.
- Reserva de exemplar específico (a reserva é do livro).

## Decisions

**Novo estado `reservado` no Exemplar.** O estado passa a ser `disponível | emprestado | reservado`. Alternativa rejeitada: a reserva não segurar o exemplar e apenas avisar o leitor; nesse caso outro leitor poderia pegar o exemplar antes, quebrando a fila. Esta decisão altera o agregado Exemplar de `03-catalogo-livros-leitores` e a regra de devolução de `04-emprestimo-devolucao`; os deltas estão em `specs/catalogo-livros/spec.md` e `specs/emprestimo/spec.md`.

**Fila como ordenação por data de criação da reserva.** A posição é derivada, não armazenada. Cancelamentos e expirações não exigem renumeração.

**Atendimento síncrono na devolução.** A devolução, na mesma transação, verifica a fila do livro e, se houver reserva ativa, muda o exemplar para `reservado`. Usa `SELECT ... FOR UPDATE` na reserva escolhida para evitar dois atendimentos simultâneos.

**Expiração na leitura, igual ao atraso de empréstimo.** Reserva atendida com prazo vencido é tratada como expirada quando consultada ou quando um novo evento toca o livro (devolução ou nova reserva). Trade-off: um exemplar pode ficar "reservado" além do prazo se ninguém consultar nem tocar o livro. Mitigação: a fila é reavaliada no início de qualquer operação sobre o livro.

**Premissas (confirmar):** prazo de retirada de 3 dias, sem limite de reservas por leitor, fila ilimitada.

## Risks / Trade-offs

- [Exemplar reservado fica preso se o leitor não retira e ninguém consulta o livro] → Reavaliação da fila em toda operação sobre o livro; job de fundo fica como evolução se for necessário.
- [Mudança no agregado Exemplar afeta contagem de disponíveis já especificada] → Disponíveis passa a excluir reservados; spec de estoque atualizada pelo delta `specs/catalogo-livros/spec.md`.
- [Retirada e devolução concorrentes no mesmo livro] → Bloqueio de linha no exemplar e na reserva, na mesma ordem em todas as operações, para evitar deadlock.
