# Spec Delta

## ADDED Requirements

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
