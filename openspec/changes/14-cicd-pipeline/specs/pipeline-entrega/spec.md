# Spec Delta

## ADDED Requirements

### Requirement: Integração contínua com testes
O pipeline SHALL executar build e testes unitários e de integração em todo pull request e em toda alteração na `main`, e SHALL bloquear a entrega quando qualquer teste falhar.

#### Scenario: Pull request com teste falhando
- **WHEN** um pull request contém um teste que falha
- **THEN** o pipeline termina com falha e o pull request não pode ser mesclado pelo fluxo de entrega

#### Scenario: Testes de integração com banco
- **WHEN** o pipeline executa os testes de integração
- **THEN** o banco PostgreSQL é provisionado para o teste e descartado ao final

### Requirement: Imagem publicada com tag do commit
O pipeline SHALL construir a imagem da API e publicá-la em um registro de contêineres com tag igual ao SHA do commit, somente quando os testes passarem na `main`.

#### Scenario: Imagem após testes verdes
- **WHEN** os testes passam em um commit da `main`
- **THEN** a imagem é publicada com o SHA do commit como tag

#### Scenario: Imagem não publicada com teste falho
- **WHEN** algum teste falha em um commit da `main`
- **THEN** nenhuma imagem é publicada para aquele commit

### Requirement: Deploy do banco e da aplicação em ordem
O pipeline SHALL aplicar a infraestrutura do banco antes da aplicação dos manifestos, e SHALL aplicar os manifestos com a tag da imagem recém-publicada.

#### Scenario: Ordem do deploy
- **WHEN** a entrega é executada na `main`
- **THEN** o Terraform do banco é aplicado antes de `kubectl apply`, e o Deployment referencia a imagem com o SHA do commit

#### Scenario: Falha no banco
- **WHEN** a aplicação do Terraform do banco falha
- **THEN** a aplicação dos manifestos não é executada

### Requirement: Segredos fora dos logs e do repositório
O pipeline SHALL obter credenciais de GitHub Secrets e SHALL NOT imprimir seus valores nos logs.

#### Scenario: Credencial no log
- **WHEN** o pipeline executa qualquer etapa que usa credencial
- **THEN** o valor da credencial aparece mascarado ou não aparece no log

#### Scenario: Pull request de fork
- **WHEN** um pull request vem de um fork
- **THEN** o pipeline não recebe segredos de implantação
