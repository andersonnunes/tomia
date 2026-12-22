# Spec Delta

## MODIFIED Requirements

### Requirement: API documentada
O sistema SHALL publicar a documentação OpenAPI de todas as rotas REST expostas, navegável via Swagger UI, somente quando executado no ambiente de desenvolvimento. Em ambientes de implantação, a documentação SHALL NOT ser publicada.

#### Scenario: Documentação disponível
- **WHEN** um cliente acessa a rota de documentação Swagger em ambiente de desenvolvimento
- **THEN** o sistema responde com a interface listando todas as rotas REST disponíveis

#### Scenario: Documentação indisponível em implantação
- **WHEN** um cliente acessa a rota de documentação Swagger em ambiente de implantação
- **THEN** o sistema responde com status HTTP 404

## ADDED Requirements

### Requirement: Comunicação somente por HTTPS
O sistema SHALL aceitar tráfego somente por HTTPS em ambiente de implantação, redirecionar requisições HTTP para HTTPS e informar ao cliente a política de transporte segura por HSTS.

#### Scenario: Requisição HTTP em implantação
- **WHEN** um cliente envia uma requisição HTTP simples a um ambiente de implantação
- **THEN** o sistema responde com redirecionamento para o endereço HTTPS correspondente

#### Scenario: Resposta com HSTS
- **WHEN** um cliente recebe uma resposta HTTPS de um ambiente de implantação
- **THEN** a resposta inclui o cabeçalho de política de transporte segura

### Requirement: Implantação sem credenciais padrão
O sistema SHALL exigir que as credenciais do banco de dados e do administrador sejam informadas pelo operador, e a orquestração de contêineres SHALL NOT fornecer valores padrão para elas.

#### Scenario: Credencial do banco ausente
- **WHEN** o operador executa a orquestração sem informar a senha do banco de dados
- **THEN** a orquestração recusa a subida e indica a variável ausente

#### Scenario: Banco não exposto na rede
- **WHEN** a orquestração sobe a aplicação e o banco de dados
- **THEN** a porta do banco não fica publicada no host do operador, acessível somente entre os contêineres
