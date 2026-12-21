# reserva Specification

## Purpose

Define as reservas de livros da biblioteca: o leitor entra na fila quando não há exemplar disponível, recebe o exemplar devolvido na ordem de chegada e tem prazo para retirá-lo, com status atualizado automaticamente.

## Requirements

### Requirement: Criação de reserva
O sistema SHALL permitir ao leitor cadastrado reservar um livro sem exemplar disponível, e SHALL colocar a reserva na fila do livro em ordem de chegada.

#### Scenario: Reserva com livro indisponível
- **WHEN** um leitor sem empréstimo atrasado reserva um livro que não tem exemplar disponível
- **THEN** o sistema cria a reserva com status ativa, na posição seguinte da fila, e responde com status HTTP 201

#### Scenario: Livro com exemplar disponível
- **WHEN** um leitor tenta reservar um livro que tem exemplar disponível
- **THEN** o sistema responde com status HTTP 409 orientando o empréstimo direto

#### Scenario: Reserva duplicada
- **WHEN** um leitor tenta reservar um livro para o qual já tem reserva ativa
- **THEN** o sistema responde com status HTTP 409 e não cria outra reserva

#### Scenario: Leitor com empréstimo atrasado
- **WHEN** um leitor com empréstimo em status atrasado tenta reservar um livro que não tem exemplar disponível
- **THEN** o sistema responde com status HTTP 422 e não cria reserva

### Requirement: Atendimento da fila na devolução
O sistema SHALL, quando um exemplar de um livro com fila é devolvido, reservar esse exemplar para o primeiro leitor ativo da fila e marcar a reserva como atendida, com prazo de retirada.

#### Scenario: Devolução com fila
- **WHEN** um exemplar é devolvido e o livro tem duas reservas ativas
- **THEN** o sistema marca o exemplar como reservado para o primeiro da fila e a reserva dele como atendida, com prazo de retirada de três dias

#### Scenario: Devolução sem fila
- **WHEN** um exemplar é devolvido e o livro não tem reservas ativas
- **THEN** o exemplar volta ao estado disponível

### Requirement: Retirada do exemplar reservado
O sistema SHALL permitir que o leitor com reserva atendida retire o exemplar dentro do prazo, registrando um empréstimo, e SHALL impedir que outro leitor empreste o exemplar reservado.

#### Scenario: Retirada no prazo
- **WHEN** o leitor da reserva atendida retira o exemplar dentro do prazo
- **THEN** o sistema registra o empréstimo, marca a reserva como concluída e responde com status HTTP 201

#### Scenario: Empréstimo de exemplar reservado a outro leitor
- **WHEN** um administrador tenta emprestar a um leitor diferente um exemplar reservado
- **THEN** o sistema responde com status HTTP 409 e não cria empréstimo

### Requirement: Expiração da reserva atendida
O sistema SHALL marcar a reserva atendida como expirada quando o prazo de retirada vence e a fila é reavaliada, na consulta do livro ou em qualquer operação sobre ele, e SHALL passar o exemplar para o próximo da fila ou liberá-lo.

#### Scenario: Prazo vencido com fila
- **WHEN** o prazo de retirada de uma reserva atendida vence e há outra reserva ativa na fila
- **THEN** a primeira reserva passa a expirada, o exemplar é reservado para o próximo da fila e essa reserva passa a atendida

#### Scenario: Prazo vencido sem fila
- **WHEN** o prazo de retirada vence e não há outra reserva ativa
- **THEN** a reserva passa a expirada e o exemplar volta ao estado disponível

### Requirement: Cancelamento de reserva
O sistema SHALL permitir cancelar uma reserva ativa pelo leitor ou pelo administrador, e SHALL reorganizar a fila após o cancelamento.

#### Scenario: Cancelamento pelo leitor
- **WHEN** o leitor cancela a própria reserva ativa
- **THEN** o sistema marca a reserva como cancelada, responde com status HTTP 200 e remove o leitor da fila

#### Scenario: Cancelamento de reserva de outro leitor
- **WHEN** um leitor tenta cancelar uma reserva que não é dele
- **THEN** o sistema responde com status HTTP 404 e não altera a reserva
