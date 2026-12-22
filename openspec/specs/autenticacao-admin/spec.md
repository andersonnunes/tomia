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

### Requirement: Limite de tentativas de login
O sistema SHALL limitar as tentativas de autenticação por origem. Ao exceder o limite dentro da janela de tempo, o sistema SHALL recusar novas tentativas com status HTTP 429 até a janela se encerrar, sem avaliar as credenciais.

#### Scenario: Tentativas dentro do limite
- **WHEN** uma origem envia tentativas de login abaixo do limite configurado na janela de tempo
- **THEN** o sistema avalia as credenciais normalmente e responde 200 ou 401 conforme o resultado

#### Scenario: Limite excedido
- **WHEN** uma origem excede o limite de tentativas de login na janela de tempo
- **THEN** o sistema responde com status HTTP 429 sem avaliar as credenciais, mesmo que estejam corretas

#### Scenario: Limite reiniciado após a janela
- **WHEN** a janela de tempo de uma origem bloqueada se encerra
- **THEN** o sistema volta a avaliar as credenciais enviadas por essa origem

### Requirement: Usuário administrador configurado explicitamente
O sistema SHALL exigir que o nome de usuário do administrador seja informado por configuração na inicialização, e SHALL NOT usar um nome de usuário padrão.

#### Scenario: Usuário administrador ausente
- **WHEN** a aplicação inicia sem a configuração do nome de usuário do administrador
- **THEN** o sistema encerra a inicialização com mensagem que identifica a variável ausente

#### Scenario: Implantação sem usuário padrão
- **WHEN** o operador sobe o ambiente sem informar o nome de usuário do administrador
- **THEN** a orquestração não inicia a API e não aceita o nome `admin` como credencial válida
