# Spec Delta

## ADDED Requirements

### Requirement: Manifestos de implantação da API
O projeto SHALL fornecer manifestos Kubernetes para a API com Deployment, Service, ConfigMap e Secret, aplicáveis em conjunto a partir da pasta `k8s`.

#### Scenario: Aplicação dos manifestos
- **WHEN** o operador aplica os manifestos da pasta `k8s` em um cluster sem o namespace criado
- **THEN** o Deployment, o Service, o ConfigMap e o Secret são criados no namespace do Tomia

#### Scenario: Validação sem cluster
- **WHEN** o operador executa a renderização dos manifestos sem conectar a um cluster
- **THEN** a renderização conclui sem erro de sintaxe

### Requirement: Configuração separada de segredos
O sistema SHALL receber configuração não sensível por ConfigMap e credenciais por Secret, e os manifestos versionados SHALL NOT conter valores reais de credenciais.

#### Scenario: Credencial no Secret
- **WHEN** a API inicia no cluster
- **THEN** a senha do banco, a chave JWT, as chaves de CPF e a senha do administrador são lidas do Secret

#### Scenario: Manifesto sem credencial real
- **WHEN** o repositório é inspecionado
- **THEN** o Secret versionado contém apenas placeholders, e não há valor de credencial em texto claro

### Requirement: Sondas de saúde
O Deployment SHALL definir sonda de prontidão que considera a disponibilidade do banco e sonda de vivacidade que considera somente o processo da API, para que a indisponibilidade do banco não cause reinício dos pods.

#### Scenario: Banco indisponível
- **WHEN** o banco de dados fica inacessível
- **THEN** a sonda de prontidão falha, o pod é retirado do Service, e o pod não é reiniciado

#### Scenario: Processo saudável
- **WHEN** o processo da API responde à sonda de vivacidade
- **THEN** o pod permanece em execução

### Requirement: Escalonamento automático por CPU e memória
O sistema SHALL definir um HorizontalPodAutoscaler para o Deployment da API com metas de utilização de CPU e de memória, e SHALL manter o número de réplicas entre um mínimo e um máximo configurados.

#### Scenario: Carga de CPU acima da meta
- **WHEN** a utilização média de CPU dos pods ultrapassa a meta configurada
- **THEN** o HPA aumenta o número de réplicas até o máximo configurado

#### Scenario: Carga de memória acima da meta
- **WHEN** a utilização média de memória dos pods ultrapassa a meta configurada
- **THEN** o HPA aumenta o número de réplicas até o máximo configurado

#### Scenario: Carga baixa
- **WHEN** a utilização cai abaixo das metas por tempo suficiente
- **THEN** o HPA reduz o número de réplicas sem descer do mínimo configurado
