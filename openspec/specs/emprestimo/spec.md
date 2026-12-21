# emprestimo Specification

## Purpose

Define o ciclo de empréstimo e devolução de exemplares da biblioteca, o status que muda automaticamente conforme as ações e os prazos, a consulta do leitor pela API e o indicador de tempo médio de empréstimo.

## Requirements

### Requirement: Registro de empréstimo
O sistema SHALL registrar o empréstimo de um exemplar disponível a um leitor cadastrado, e SHALL marcar o exemplar como emprestado.

#### Scenario: Empréstimo válido
- **WHEN** um administrador registra o empréstimo de um exemplar disponível a um leitor sem empréstimo atrasado
- **THEN** o sistema cria o empréstimo com status ativo, define a data de devolução prevista e responde com status HTTP 201

#### Scenario: Exemplar já emprestado
- **WHEN** um administrador tenta emprestar um exemplar que está emprestado
- **THEN** o sistema responde com status HTTP 409 e não cria empréstimo

#### Scenario: Exemplar reservado para outro leitor
- **WHEN** um administrador tenta emprestar a um leitor um exemplar reservado para outro leitor
- **THEN** o sistema responde com status HTTP 409 e não cria empréstimo

#### Scenario: Limite de empréstimos atingido
- **WHEN** um administrador tenta emprestar a um leitor que já atingiu o limite configurado de empréstimos ativos (padrão três)
- **THEN** o sistema responde com status HTTP 422 e não cria empréstimo

#### Scenario: Leitor com empréstimo atrasado
- **WHEN** um administrador tenta emprestar a um leitor que possui empréstimo em status atrasado
- **THEN** o sistema responde com status HTTP 422 e não cria empréstimo

#### Scenario: Leitor não cadastrado
- **WHEN** um administrador tenta registrar empréstimo para um leitor inexistente
- **THEN** o sistema responde com status HTTP 404 e não cria empréstimo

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

### Requirement: Status automático do empréstimo
O sistema SHALL manter o status do empréstimo atualizado conforme as ações registradas e a data atual: ativo enquanto dentro do prazo, atrasado após o prazo sem devolução, e devolvido após a devolução.

#### Scenario: Passagem do prazo
- **WHEN** a data atual ultrapassa a data de devolução prevista de um empréstimo não devolvido
- **THEN** a consulta do empréstimo informa status atrasado

#### Scenario: Devolução de empréstimo atrasado
- **WHEN** um empréstimo atrasado é devolvido
- **THEN** o status passa a devolvido e a multa de atraso não é registrada nesta versão

### Requirement: Consulta do leitor
O sistema SHALL permitir ao leitor consultar, pela API e sem autenticação administrativa, seus empréstimos ativos e atrasados e o histórico de devoluções, identificado pelo CPF.

#### Scenario: Consulta com CPF válido
- **WHEN** um cliente consulta empréstimos informando um CPF cadastrado
- **THEN** o sistema retorna os empréstimos com status e datas, e não expõe dados de outros leitores

#### Scenario: CPF não cadastrado
- **WHEN** um cliente consulta empréstimos informando um CPF não cadastrado
- **THEN** o sistema responde com status HTTP 404

### Requirement: Tempo médio de empréstimo
O sistema SHALL calcular, para um período informado, o tempo médio em dias entre o registro de empréstimo e a devolução, considerando somente empréstimos devolvidos no período.

#### Scenario: Cálculo no período
- **WHEN** um administrador consulta o tempo médio de um período com dois empréstimos devolvidos de 4 e 8 dias
- **THEN** o sistema informa média de 6 dias e a quantidade de empréstimos considerados

#### Scenario: Período sem devoluções
- **WHEN** um administrador consulta o tempo médio de um período sem devoluções
- **THEN** o sistema informa média nula e quantidade zero
