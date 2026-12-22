# Spec Delta

## ADDED Requirements

### Requirement: Cluster Kubernetes provisionado por código
O projeto SHALL provisionar o cluster Kubernetes por scripts Terraform versionados na pasta `infra`, com o componente de métricas necessário ao escalonamento automático instalado.

#### Scenario: Provisionamento do cluster
- **WHEN** o operador executa o plano e a aplicação do Terraform com credenciais válidas
- **THEN** o cluster Kubernetes é criado e o endereço de acesso é exposto como saída

#### Scenario: Métricas disponíveis
- **WHEN** o cluster provisionado recebe os manifestos da aplicação
- **THEN** o escalonamento automático consegue ler as métricas de CPU e de memória

### Requirement: Banco de dados provisionado por código
O projeto SHALL provisionar o banco PostgreSQL por scripts Terraform, com acesso restrito à rede do cluster e sem exposição pública.

#### Scenario: Banco sem acesso público
- **WHEN** o banco é provisionado
- **THEN** o endereço do banco não é acessível pela internet pública

#### Scenario: Saída de conexão
- **WHEN** o provisionamento do banco termina
- **THEN** o Terraform expõe como saída o host, a porta e o nome do banco, sem expor a senha em texto claro

### Requirement: Estado remoto e sem credenciais no repositório
O Terraform SHALL armazenar o estado em backend remoto com bloqueio, e o repositório SHALL NOT conter credenciais, arquivos de estado nem valores sensíveis em texto claro.

#### Scenario: Execução concorrente
- **WHEN** dois operadores tentam aplicar a mesma infraestrutura ao mesmo tempo
- **THEN** o segundo aplicar aguarda ou falha pelo bloqueio, sem corromper o estado

#### Scenario: Arquivo de estado versionado
- **WHEN** o repositório é inspecionado
- **THEN** não há arquivo `terraform.tfstate` nem variáveis com valores sensíveis preenchidos

### Requirement: Recursos documentados
O projeto SHALL documentar, em `infra/README.md`, cada recurso criado pelo Terraform, sua finalidade e a forma de destruí-lo.

#### Scenario: Lista de recursos
- **WHEN** o leitor consulta a documentação de infraestrutura
- **THEN** encontra a lista de recursos de cluster e de banco com a finalidade de cada um
