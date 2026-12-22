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

### Requirement: CPF criptografado em repouso
O sistema SHALL armazenar o CPF do leitor criptografado no banco de dados. O sistema SHALL manter a unicidade do CPF e a busca por CPF por meio de um índice derivado que não permite recuperar o CPF original.

#### Scenario: CPF não legível no banco
- **WHEN** um leitor é cadastrado com CPF válido
- **THEN** o valor armazenado no banco não contém os 11 dígitos do CPF em texto claro

#### Scenario: Unicidade preservada
- **WHEN** um administrador cadastra um leitor com CPF já existente, ainda que armazenado criptografado
- **THEN** o sistema responde com status HTTP 409 e não cria outro leitor

#### Scenario: Busca por CPF funciona após criptografia
- **WHEN** um cliente consulta empréstimos informando um CPF cadastrado
- **THEN** o sistema localiza o leitor pelo índice derivado e retorna os empréstimos normalmente

### Requirement: Migração de CPF já armazenado
O sistema SHALL converter os CPFs já cadastrados para o formato criptografado e para o índice derivado antes de a nova versão atender requisições.

#### Scenario: Leitores existentes após a migração
- **WHEN** a migração é aplicada a um banco com leitores cadastrados
- **THEN** cada leitor mantém seu CPF válido para a busca e para a unicidade, sem perda de registros

### Requirement: Documento de identificação restrito a CPF
O sistema SHALL identificar leitores somente por CPF. O sistema SHALL NOT aceitar CNPJ como documento de identificação de leitor, pois o público da biblioteca é composto por pessoas físicas.

#### Scenario: CNPJ enviado no cadastro
- **WHEN** um administrador envia um CNPJ no campo de documento de um leitor
- **THEN** o sistema responde com status HTTP 400 e indica o campo de documento como inválido
