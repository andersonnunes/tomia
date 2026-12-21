# Proposal

## Why

Quando todos os exemplares de um livro estão emprestados, o leitor precisa de uma forma de garantir o próximo exemplar disponível. A reserva é um fluxo central do tema e não cabe no empréstimo, pois tem regras próprias de fila e expiração.

## What Changes

- Criação de reserva de um livro por um leitor, somente quando não há exemplar disponível. Com exemplar disponível, o leitor é orientado a fazer empréstimo direto.
- Fila de reservas por livro, em ordem de chegada.
- Atendimento da reserva quando um exemplar é devolvido: o primeiro da fila é notificado e tem o exemplar reservado para si.
- Cancelamento de reserva pelo leitor ou pelo administrador.
- Status da reserva (ativa, atendida, concluída, cancelada, expirada) atualizado automaticamente.

## Capabilities

### New Capabilities
- `reserva`: criação, fila, atendimento e cancelamento de reservas de livros.

### Modified Capabilities
- `catalogo-livros`: novo estado `reservado` do exemplar; disponíveis passam a excluir exemplares reservados.
- `emprestimo`: a devolução encaminha o exemplar à fila de reserva quando há reservas ativas.

## Impact

- Agregado de Reserva no domínio, que referencia Livro e Leitor e lê a disponibilidade de Exemplar.
- Integração com a devolução de `04-emprestimo-devolucao` para atender a fila.
- Depende de `04-emprestimo-devolucao`, `03-catalogo-livros-leitores` e `02-autenticacao-jwt-admin`.
- Notificação ao leitor: no MVP, apenas status consultável pela API (sem envio de e-mail ou SMS).
