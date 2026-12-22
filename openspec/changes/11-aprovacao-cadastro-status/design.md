# Design

## Premissas (a confirmar)

- **Entidade do fluxo:** o cadastro de leitor. Alternativas descartadas nesta change: reserva e empréstimo.
- **Abertura pública:** a solicitação é aberta sem autenticação, pois é o próprio interessado quem pede o cadastro. Para conter abuso, a abertura reutiliza a política de limite de requisições já usada no login (janela fixa, por IP).
- **Exclusão lógica:** "finalizado" significa aprovada ou recusada. Ao finalizar, a solicitação recebe `excluido_em`; as consultas por listagem filtram esse campo, e a consulta por identificador continua funcionando.

## Abordagem

- **Modelo:** agregado `SolicitacaoCadastro` em `Domain`, com estados `Pendente`, `Aprovada` e `Recusada`. Transições inválidas lançam exceção de domínio, e a API traduz para 409.
- **Casos de uso em `Application`:** `AbrirSolicitacao`, `ConsultarSolicitacao`, `ListarSolicitacoes`, `DecidirSolicitacao` e `ExcluirSolicitacao`. Dependem apenas de portas: `IRepositorioSolicitacoes`, `IRepositorioLeitores`, `INotificadorEmail` e `IVerificadorSegredo`.
- **CPF:** reutiliza a criptografia e o índice derivado de `cadastro-leitores`, sem nova implementação.
- **Decisão externa:** o segredo chega em cabeçalho próprio e é comparado em tempo constante. Sem segredo configurado, o endpoint de decisão responde 503 em vez de aceitar requisições.
- **E-mail:** adaptador SMTP em `Infrastructure`, enviado após a gravação da decisão. Falha de envio é registrada em log e não reverte a decisão. Retentativa automática fica fora do escopo desta change.

## Alternativas consideradas

- **Fila de mensagens para o e-mail (outbox):** garante entrega, mas acrescenta um componente. Adiada; registrada como evolução se a falha de e-mail se mostrar frequente.
- **Decisão pela API administrativa (JWT):** descartada, porque o enunciado pede aprovação por notificação externa, e a notificação não tem conta de administrador.

## Impacto no banco

- Nova tabela `solicitacoes_cadastro` com `id`, `nome`, `cpf_criptografado`, `cpf_indice`, `email`, `status`, `criado_em`, `decidido_em` e `excluido_em`.
- Migração nova; nenhuma tabela existente é alterada.

## Riscos

- Abertura pública pode ser usada para encher a fila. Mitigação: limite por IP e exclusão de solicitações antigas pendentes fica para evolução.
- O e-mail do solicitante é dado pessoal. Mitigação: não é gravado em log.
