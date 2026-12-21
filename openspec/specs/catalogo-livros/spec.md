# catalogo-livros Specification

## Purpose

Define o cadastro de livros e de exemplares físicos da biblioteca, incluindo o controle de disponibilidade (estoque) que os fluxos de empréstimo e reserva consultam.

## Requirements

### Requirement: Cadastro de livro
O sistema SHALL permitir cadastrar um livro com título, autor e ISBN válido, e SHALL rejeitar ISBN inválido.

#### Scenario: Cadastro válido
- **WHEN** um administrador envia título, autor e um ISBN-13 válido
- **THEN** o sistema cria o livro e responde com status HTTP 201 e o identificador do livro

#### Scenario: ISBN inválido
- **WHEN** um administrador envia um ISBN cujo dígito verificador não confere
- **THEN** o sistema responde com status HTTP 400 e indica o campo ISBN como inválido

#### Scenario: ISBN já cadastrado
- **WHEN** um administrador cadastra um livro com ISBN que já existe
- **THEN** o sistema responde com status HTTP 409 e não cria outro livro

### Requirement: Cadastro de exemplar
O sistema SHALL permitir cadastrar exemplares físicos vinculados a um livro existente, cada um com estado de disponibilidade.

#### Scenario: Exemplar de livro existente
- **WHEN** um administrador cadastra um exemplar para um livro existente
- **THEN** o sistema cria o exemplar com estado disponível e responde com status HTTP 201

#### Scenario: Exemplar de livro inexistente
- **WHEN** um administrador cadastra um exemplar para um identificador de livro que não existe
- **THEN** o sistema responde com status HTTP 404 e não cria o exemplar

### Requirement: Controle de estoque
O sistema SHALL informar, para cada livro, a quantidade de exemplares disponíveis (no estado disponível, excluindo exemplares reservados) e a quantidade total cadastrada.

#### Scenario: Consulta de estoque
- **WHEN** um administrador consulta um livro com quatro exemplares, sendo um emprestado
- **THEN** o sistema informa total 4 e disponíveis 3

#### Scenario: Estoque com exemplar reservado
- **WHEN** um administrador consulta um livro com quatro exemplares, sendo um emprestado e um reservado para um leitor
- **THEN** o sistema informa total 4 e disponíveis 2

### Requirement: Listagem e detalhamento de livros
O sistema SHALL listar livros com paginação e permitir consultar o detalhamento de um livro, incluindo seus exemplares.

#### Scenario: Listagem paginada
- **WHEN** um administrador lista livros informando página e tamanho
- **THEN** o sistema retorna no máximo o tamanho pedido e o total de registros

#### Scenario: Detalhamento
- **WHEN** um administrador consulta um livro existente
- **THEN** o sistema retorna os dados do livro, seu estoque e a lista de exemplares

### Requirement: Atualização e remoção de livro
O sistema SHALL permitir atualizar título e autor de um livro, e SHALL remover um livro somente quando não houver exemplares emprestados.

#### Scenario: Remoção com exemplar emprestado
- **WHEN** um administrador tenta remover um livro que possui exemplar emprestado
- **THEN** o sistema responde com status HTTP 409 e mantém o livro cadastrado
