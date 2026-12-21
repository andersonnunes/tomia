# autenticacao-admin Specification

## Purpose

Define a autenticação por token JWT das APIs administrativas da biblioteca, garantindo que operações de cadastro, estoque e gestão só sejam executadas por usuários autenticados.

## Requirements

### Requirement: Emissão de token
O sistema SHALL emitir um token JWT com validade limitada para um administrador que informa credenciais válidas.

#### Scenario: Credenciais válidas
- **WHEN** um administrador envia credenciais válidas para a rota de autenticação
- **THEN** o sistema responde com status HTTP 200 e um token JWT com data de expiração

#### Scenario: Credenciais inválidas
- **WHEN** um administrador envia senha incorreta
- **THEN** o sistema responde com status HTTP 401 e não emite token

### Requirement: Proteção das rotas administrativas
O sistema SHALL exigir um token JWT válido em todas as rotas administrativas, e SHALL responder 401 quando o token estiver ausente, malformado, expirado ou com assinatura inválida.

#### Scenario: Chamada sem token
- **WHEN** um cliente chama uma rota administrativa sem cabeçalho de autorização
- **THEN** o sistema responde com status HTTP 401

#### Scenario: Token expirado
- **WHEN** um cliente chama uma rota administrativa com token expirado
- **THEN** o sistema responde com status HTTP 401

#### Scenario: Token válido
- **WHEN** um cliente chama uma rota administrativa com token válido e não expirado
- **THEN** o sistema processa a requisição normalmente

### Requirement: Rotas públicas
O sistema SHALL manter acessíveis sem token as rotas de saúde, de documentação, de autenticação e de consulta do leitor definidas nas demais changes.

#### Scenario: Saúde sem token
- **WHEN** um cliente chama a rota de saúde sem token
- **THEN** o sistema responde normalmente, sem exigir autenticação

#### Scenario: Login sem token
- **WHEN** um administrador chama a rota de autenticação sem token, enviando credenciais
- **THEN** o sistema processa as credenciais normalmente, sem exigir token prévio
