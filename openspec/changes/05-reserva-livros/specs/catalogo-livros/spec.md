# Spec Delta

## MODIFIED Requirements

### Requirement: Controle de estoque
O sistema SHALL informar, para cada livro, a quantidade de exemplares disponíveis (no estado disponível, excluindo exemplares reservados) e a quantidade total cadastrada.

#### Scenario: Consulta de estoque
- **WHEN** um administrador consulta um livro com quatro exemplares, sendo um emprestado
- **THEN** o sistema informa total 4 e disponíveis 3

#### Scenario: Estoque com exemplar reservado
- **WHEN** um administrador consulta um livro com quatro exemplares, sendo um emprestado e um reservado para um leitor
- **THEN** o sistema informa total 4 e disponíveis 2
