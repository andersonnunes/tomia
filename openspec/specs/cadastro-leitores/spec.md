# cadastro-leitores Specification

## Purpose

Define o cadastro de leitores da biblioteca, identificados por CPF, com validação do documento e operações administrativas de manutenção.

## Requirements

### Requirement: Cadastro de leitor por CPF
O sistema SHALL cadastrar leitores identificados por CPF válido, e SHALL rejeitar CPF inválido ou já cadastrado.

#### Scenario: Cadastro válido
- **WHEN** um administrador envia nome e um CPF válido ainda não cadastrado
- **THEN** o sistema cria o leitor e responde com status HTTP 201 e o identificador do leitor

#### Scenario: CPF inválido
- **WHEN** um administrador envia um CPF cujo dígito verificador não confere
- **THEN** o sistema responde com status HTTP 400 e indica o campo CPF como inválido

#### Scenario: CPF já cadastrado
- **WHEN** um administrador cadastra um leitor com CPF já existente
- **THEN** o sistema responde com status HTTP 409 e não cria outro leitor

### Requirement: Proteção de dado sensível na resposta
O sistema SHALL exibir o CPF do leitor mascarado em todas as respostas, exceto no retorno do cadastro, que exibe o CPF completo.

#### Scenario: Consulta mascarada
- **WHEN** um administrador consulta um leitor com CPF 123.456.789-09
- **THEN** a resposta exibe o CPF mascarado, mostrando apenas os três últimos dígitos

### Requirement: Atualização e remoção de leitor
O sistema SHALL permitir atualizar o nome de um leitor e SHALL remover um leitor somente quando ele não tiver empréstimos ativos.

#### Scenario: Remoção com empréstimo ativo
- **WHEN** um administrador tenta remover um leitor que possui empréstimo ativo
- **THEN** o sistema responde com status HTTP 409 e mantém o leitor cadastrado

#### Scenario: Remoção sem pendências
- **WHEN** um administrador remove um leitor sem empréstimos ativos
- **THEN** o sistema remove o leitor e responde com status HTTP 204

### Requirement: Listagem e detalhamento de leitores
O sistema SHALL listar leitores com paginação e permitir consultar o detalhamento de um leitor.

#### Scenario: Listagem paginada
- **WHEN** um administrador lista leitores informando página e tamanho
- **THEN** o sistema retorna no máximo o tamanho pedido e o total de registros
