# Spec Delta

## ADDED Requirements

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
