# Tasks

## 1. Configuração e implantação sem padrões

- [x] 1.1 Remover valores padrão de `POSTGRES_PASSWORD`, `POSTGRES_USER`, `POSTGRES_DB` e `ADMIN_USUARIO` no `docker-compose.yml`, usando `:?`. Verificar com `docker compose config` sem variáveis: deve falhar indicando a variável ausente.
- [x] 1.2 Remover a publicação da porta 5432 do serviço `db`. Verificar com `docker compose config` que `db` não tem `ports`.
- [x] 1.3 Exigir `ADMIN_USUARIO` na `ConfiguracaoAutenticacao.Carregar`, sem padrão `admin`. Verificar com teste unitário: variável ausente lança `InvalidOperationException` com o nome da variável.
- [x] 1.4 Atualizar o README: variáveis obrigatórias, remoção da porta do banco e como conectar a partir do host. Verificar por revisão do diff do README.

## 2. Documentação OpenAPI só em desenvolvimento

- [x] 2.1 Envolver `UseSwaggerUI` e `MapOpenApi` em `if (app.Environment.IsDevelopment())` em `Program.cs`. Verificar com teste de integração: em ambiente de implantação, `/swagger` e `/openapi/v1.json` respondem 404.
- [x] 2.2 Verificar com teste de integração que, em desenvolvimento, `/openapi/v1.json` continua respondendo 200.

## 3. HTTPS e HSTS

- [x] 3.1 Ativar `UseHttpsRedirection` e `UseHsts` fora de desenvolvimento. Verificar com teste de integração: resposta em implantação inclui `Strict-Transport-Security` e redirecionamento de HTTP.
- [x] 3.2 Configurar `ForwardedHeaders` com a lista explícita de proxies confiáveis, lida da configuração. Verificar com teste de integração: `X-Forwarded-For` de proxy confiável é usado como IP do cliente; de origem não confiável é ignorado.
- [x] 3.3 Documentar no README o proxy de TLS como pré-requisito de implantação. Verificar por revisão do README.

## 4. Limite de tentativas de login

- [x] 4.1 Registrar a política de rate limiting de login (janela fixa, particionada por IP, limite configurável) e aplicá-la ao `POST /auth/login`. Verificar com teste de integração: a tentativa acima do limite responde 429 sem avaliar a senha.
- [x] 4.2 Verificar com teste de integração que, após a janela, as credenciais voltam a ser avaliadas.
- [x] 4.3 Incluir `Retry-After` na resposta 429. Verificar com teste de integração do cabeçalho.

## 5. Limite na consulta pública por CPF

- [x] 5.1 Registrar a política de rate limiting da consulta de empréstimos e aplicá-la a `GET /consulta/emprestimos`. Verificar com teste de integração: excedido o limite, responde 429 e não consulta o CPF.
- [x] 5.2 Verificar com teste de integração que CPF não cadastrado continua respondendo 404 dentro do limite.

## 6. Criptografia do CPF

- [x] 6.1 Adicionar à configuração `CPF_CHAVE_CRIPTOGRAFIA` (32 bytes) e `CPF_CHAVE_INDICE`, com falha de inicialização se ausentes ou com tamanho errado. Verificar com teste unitário.
- [x] 6.2 Implementar o serviço de cifra AES-256-GCM (nonce aleatório por valor) e o cálculo do índice HMAC-SHA256 dos 11 dígitos. Verificar com teste unitário: cifrar e decifrar devolve o CPF original; dois cifrados do mesmo CPF são diferentes; o índice é igual para o mesmo CPF.
- [x] 6.3 Alterar `LeitorConfiguracao` para mapear `cpf_criptografado` e `cpf_indice` (único), por conversor, sem que o domínio `Cpf` conheça a chave. Verificar com teste unitário de configuração do modelo.
- [x] 6.4 Criar a migração EF que adiciona `cpf_criptografado` e `cpf_indice` com índice único, mantendo `cpf` por enquanto. Verificar com `dotnet ef migrations list` mostrando a nova migração.
- [x] 6.5 Implementar o passo de dados que, na inicialização e dentro de uma transação, preenche as colunas novas, confere a contagem de leitores e remove `cpf`. Verificar com teste de integração em PostgreSQL real: leitores existentes mantêm busca por CPF e unicidade.
- [x] 6.6 Garantir que a busca por CPF (`ObterPorCpfAsync`) e a checagem de unicidade (`CpfExisteAsync`) usam `cpf_indice`. Verificar com teste de integração: cadastrar, duplicar (409) e consultar empréstimos por CPF.
- [x] 6.7 Verificar com teste de integração que o valor persistido em `cpf_criptografado` não contém os 11 dígitos em texto claro.

## 7. Verificação integrada

- [x] 7.1 Executar a suíte de testes unitários e de integração completa (`dotnet test backend/Tomia.slnx`) e registrar o resultado. Verificar: todos os testes passam, incluindo os atualizados por esta change.
- [x] 7.2 Subir a stack com `docker compose up --build` usando variáveis definidas e verificar `/health` com 200. Verificar: subida completa sem credenciais padrão.

## Workflow follow-up

- Arquivar a change com `openspec archive 07-hardening-seguranca` após a implementação, para sincronizar os deltas com as specs principais.
