# Spec Delta

## ADDED Requirements

### Requirement: Abertura de solicitação de cadastro
O sistema SHALL permitir abrir uma solicitação de cadastro de leitor informando nome e CPF válido, SHALL criar a solicitação no estado pendente, e SHALL rejeitar CPF inválido ou CPF que já seja de leitor cadastrado ou de solicitação pendente.

#### Scenario: Solicitação válida
- **WHEN** um interessado envia nome e um CPF válido sem leitor cadastrado e sem solicitação pendente
- **THEN** o sistema cria a solicitação com status pendente e responde com status HTTP 201 e o identificador da solicitação

#### Scenario: CPF inválido
- **WHEN** um interessado envia um CPF cujo dígito verificador não confere
- **THEN** o sistema responde com status HTTP 400 e indica o campo CPF como inválido

#### Scenario: CPF já com solicitação pendente
- **WHEN** um interessado envia um CPF que já possui solicitação pendente
- **THEN** o sistema responde com status HTTP 409 e não cria outra solicitação

### Requirement: Consulta de status da solicitação
O sistema SHALL informar o status atual de uma solicitação pelo seu identificador, exibindo o CPF mascarado.

#### Scenario: Consulta de solicitação existente
- **WHEN** um cliente consulta uma solicitação existente pelo identificador
- **THEN** o sistema responde com status HTTP 200, o status atual e o CPF mascarado, mostrando apenas os três últimos dígitos

#### Scenario: Solicitação inexistente
- **WHEN** um cliente consulta um identificador que não corresponde a nenhuma solicitação
- **THEN** o sistema responde com status HTTP 404

### Requirement: Decisão externa de aprovação ou recusa
O sistema SHALL aceitar a decisão de aprovação ou de recusa de uma solicitação pendente somente quando a notificação trouxer o segredo compartilhado configurado, SHALL criar o leitor na aprovação, e SHALL NOT alterar uma solicitação que já foi finalizada.

#### Scenario: Aprovação com segredo válido
- **WHEN** um sistema externo envia a decisão de aprovação de uma solicitação pendente com o segredo correto
- **THEN** o sistema marca a solicitação como aprovada, cria o leitor pelo fluxo de cadastro de leitores e responde com status HTTP 200

#### Scenario: Recusa com segredo válido
- **WHEN** um sistema externo envia a decisão de recusa de uma solicitação pendente com o segredo correto
- **THEN** o sistema marca a solicitação como recusada e não cria leitor, respondendo com status HTTP 200

#### Scenario: Notificação sem segredo
- **WHEN** uma notificação de decisão chega sem o segredo ou com segredo incorreto
- **THEN** o sistema responde com status HTTP 401 e não altera a solicitação

#### Scenario: Decisão repetida
- **WHEN** uma decisão chega para uma solicitação já aprovada ou recusada
- **THEN** o sistema responde com status HTTP 409 e não cria outro leitor

### Requirement: Listagem ordenada com exclusão lógica
O sistema SHALL listar as solicitações não excluídas ordenadas por status e, dentro de cada status, pela antiguidade, da mais antiga para a mais recente, e SHALL excluir logicamente as solicitações finalizadas sem removê-las do banco.

#### Scenario: Ordenação por status e antiguidade
- **WHEN** um administrador lista as solicitações pendentes
- **THEN** o sistema retorna as solicitações pela ordem de criação, da mais antiga para a mais recente

#### Scenario: Solicitação finalizada excluída da listagem
- **WHEN** uma solicitação é aprovada ou recusada
- **THEN** a solicitação passa a ter data de exclusão lógica e não aparece mais na listagem, mas continua acessível pela consulta de status

#### Scenario: Listagem paginada
- **WHEN** um administrador lista solicitações informando página e tamanho
- **THEN** o sistema retorna no máximo o tamanho pedido e o total de registros não excluídos

### Requirement: Atualização de status por e-mail
O sistema SHALL enviar ao e-mail do solicitante uma mensagem quando o status da solicitação mudar para aprovada ou recusada, e o envio SHALL NOT desfazer a decisão registrada caso o servidor de e-mail esteja indisponível.

#### Scenario: E-mail na aprovação
- **WHEN** uma solicitação é aprovada
- **THEN** o sistema envia ao solicitante uma mensagem informando a aprovação

#### Scenario: Servidor de e-mail indisponível
- **WHEN** uma solicitação é aprovada e o servidor de e-mail não responde
- **THEN** a solicitação permanece aprovada, o sistema registra a falha em log e responde com status HTTP 200
