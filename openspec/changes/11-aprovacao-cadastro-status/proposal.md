# Proposal

## Why

O enunciado da Fase 2 exige, para o tema Biblioteca pública, um fluxo de abertura de registro com acompanhamento de status, aprovação ou recusa por notificação externa, listagem ordenada e atualização de status por e-mail. Hoje o cadastro de leitor é feito diretamente pelo administrador e não há estado intermediário nem notificação. O fluxo de aprovação foi atribuído ao cadastro de leitor, premissa a ser confirmada.

## What Changes

- Abertura de solicitação de cadastro de leitor com nome e CPF, criada no estado pendente.
- Consulta do status de uma solicitação pelo seu identificador.
- Endpoint de decisão (aprovação ou recusa) chamado por um sistema externo, autenticado por segredo compartilhado. Na aprovação, o leitor é criado pelo fluxo de `cadastro-leitores`.
- Listagem de solicitações pendentes ordenada por status e antiguidade, com exclusão lógica das solicitações finalizadas.
- Envio de e-mail ao solicitante quando o status muda.

## Capabilities

### New Capabilities
- `aprovacao-cadastro`: abertura, consulta, decisão externa, listagem e notificação por e-mail das solicitações de cadastro de leitor.

### Modified Capabilities
- Nenhuma. O cadastro direto por administrador (`cadastro-leitores`) permanece como está; a aprovação reutiliza a criação de leitor já existente.

## Impact

- APIs novas: `POST /solicitacoes-cadastro`, `GET /solicitacoes-cadastro/{id}`, `GET /solicitacoes-cadastro`, `POST /solicitacoes-cadastro/{id}/decisao` e `DELETE /solicitacoes-cadastro/{id}`.
- Banco: nova tabela de solicitações, com CPF criptografado conforme o requisito existente de `cadastro-leitores`.
- Configuração: segredo da notificação externa e parâmetros de SMTP, por variáveis de ambiente.
- Código: novos casos de uso em `Application`, adaptador SMTP e de verificação de segredo em `Infrastructure`, rotas em `Api`.
