# Spec Delta

## MODIFIED Requirements

### Requirement: Devolução de exemplar
O sistema SHALL registrar a devolução de um exemplar emprestado e marcar o empréstimo como devolvido. Se o livro tiver reservas ativas, o exemplar SHALL ser encaminhado à fila de reserva conforme `reserva`, passando ao estado reservado; caso contrário, SHALL passar ao estado disponível.

#### Scenario: Devolução no prazo
- **WHEN** um administrador registra a devolução dentro do prazo e o livro não tem reservas ativas
- **THEN** o sistema marca o empréstimo como devolvido, libera o exemplar como disponível e responde com status HTTP 200

#### Scenario: Devolução com reserva ativa
- **WHEN** um administrador registra a devolução dentro do prazo e o livro tem reservas ativas
- **THEN** o sistema marca o empréstimo como devolvido, reserva o exemplar para o primeiro leitor da fila e responde com status HTTP 200

#### Scenario: Devolução de exemplar não emprestado
- **WHEN** um administrador registra a devolução de um exemplar que não está emprestado
- **THEN** o sistema responde com status HTTP 409 e não altera nenhum registro
