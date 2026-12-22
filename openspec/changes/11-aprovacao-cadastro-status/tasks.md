# Tasks

## 1. Domínio e persistência

- [ ] 1.1 Criar o agregado `SolicitacaoCadastro` com estados e transições em `Domain`. Verificar: teste unitário rejeita transição de `Aprovada` para `Recusada`.
- [ ] 1.2 Criar a migração da tabela `solicitacoes_cadastro` com CPF criptografado e índice derivado. Verificar: a migração aplica em banco limpo e a coluna de CPF não contém o valor em texto claro.
- [ ] 1.3 Implementar `IRepositorioSolicitacoes` em `Infrastructure`. Verificar: teste de integração grava e recupera uma solicitação.

## 2. Casos de uso

- [ ] 2.1 Implementar `AbrirSolicitacao` com validação de CPF e checagem de duplicidade. Verificar: testes unitários cobrem CPF inválido, CPF com solicitação pendente e CPF de leitor existente.
- [ ] 2.2 Implementar `DecidirSolicitacao` com aprovação que cria o leitor pelo caso de uso de cadastro existente. Verificar: teste unitário confirma que a aprovação chama a criação de leitor uma vez e a recusa não chama.
- [ ] 2.3 Implementar `ListarSolicitacoes` com ordenação por status e antiguidade e filtro de `excluido_em`. Verificar: teste unitário com solicitações finalizadas e pendentes.
- [ ] 2.4 Implementar `ExcluirSolicitacao` como exclusão lógica. Verificar: teste confirma que o registro continua no banco.

## 3. Notificação e segredo

- [ ] 3.1 Implementar `IVerificadorSegredo` com comparação em tempo constante e configuração por variável de ambiente. Verificar: teste unitário com segredo correto, incorreto e ausente.
- [ ] 3.2 Implementar `INotificadorEmail` com adaptador SMTP. Verificar: teste com servidor SMTP falso recebe a mensagem de aprovação.
- [ ] 3.3 Garantir que falha no envio é registrada e não reverte a decisão. Verificar: teste de integração com SMTP indisponível responde 200 e mantém o status aprovado.

## 4. Rotas e contrato HTTP

- [ ] 4.1 Expor `POST /solicitacoes-cadastro`, `GET /solicitacoes-cadastro/{id}`, `GET /solicitacoes-cadastro`, `POST /solicitacoes-cadastro/{id}/decisao` e `DELETE /solicitacoes-cadastro/{id}`. Verificar: teste de integração de cada rota com os códigos HTTP dos cenários.
- [ ] 4.2 Aplicar o limite de requisições da abertura, reutilizando a política do login. Verificar: teste de integração responde 429 acima do limite.
- [ ] 4.3 Responder 503 no endpoint de decisão quando o segredo não estiver configurado. Verificar: teste de integração.

## 5. Documentação e collection

- [ ] 5.1 Atualizar a documentação OpenAPI e a collection de APIs com os novos endpoints. Verificar: `/openapi/v1.json` em desenvolvimento lista as cinco rotas.
- [ ] 5.2 Documentar as variáveis novas (segredo, SMTP) no README. Verificar: revisão do diff do README.
