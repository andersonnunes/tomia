# infraestrutura-api Specification

## Purpose

Define o comportamento de execução do back-end da biblioteca pública: API REST documentada, persistência em banco relacional, verificação de saúde e execução em contêiner.

## Requirements

### Requirement: API documentada
O sistema SHALL publicar a documentação OpenAPI de todas as rotas REST expostas, navegável via Swagger UI.

#### Scenario: Documentação disponível
- **WHEN** um cliente acessa a rota de documentação Swagger
- **THEN** o sistema responde com a interface listando todas as rotas REST disponíveis

### Requirement: Verificação de saúde
O sistema SHALL expor uma rota de saúde que informa se a aplicação e a conexão com o banco estão operacionais.

#### Scenario: Aplicação saudável
- **WHEN** um cliente chama a rota de saúde e o banco está acessível
- **THEN** o sistema responde com status HTTP 200 e indica que os componentes estão operacionais

#### Scenario: Banco indisponível
- **WHEN** um cliente chama a rota de saúde e o banco não está acessível
- **THEN** o sistema responde com status HTTP 503 e indica a falha no banco

### Requirement: Configuração por variáveis de ambiente
O sistema SHALL obter a conexão com o banco e os segredos de autenticação a partir de variáveis de ambiente, sem valores fixos no código.

#### Scenario: Variável obrigatória ausente
- **WHEN** a aplicação inicia sem a variável de conexão com o banco
- **THEN** o sistema encerra a inicialização com mensagem que identifica a variável ausente

### Requirement: Persistência durável
O sistema SHALL armazenar os dados de domínio em banco relacional e preservá-los entre reinicializações dos contêineres.

#### Scenario: Dados sobrevivem a reinício
- **WHEN** um registro é criado e os contêineres são parados e iniciados novamente
- **THEN** o registro continua disponível para consulta

### Requirement: Execução em contêiner
O sistema SHALL poder ser executado, junto com seu banco, por um único comando de orquestração de contêineres.

#### Scenario: Subida completa
- **WHEN** o operador executa o comando de orquestração na raiz do projeto
- **THEN** a aplicação e o banco iniciam e a rota de saúde responde com status HTTP 200
