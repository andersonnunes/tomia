# Design

## Context

A API é ASP.NET Core 11 com EF Core sobre PostgreSQL, publicada em um contêiner que escuta HTTP na porta 8080 (`backend/Dockerfile`). A autenticação administrativa é um JWT HS256 emitido por `POST /auth/login` (`ServicoAutenticacao`), com usuário e hash BCrypt vindos de variáveis de ambiente. A consulta pública de empréstimos por CPF é `GET /consulta/emprestimos` (`RotasEmprestimo`). O CPF é gravado em `leitores.cpf` como 11 dígitos, com índice único (`LeitorConfiguracao`). O `docker-compose.yml` fornece valores padrão para as credenciais do banco e publica a porta 5432. Não há limite de requisições nem configuração de HTTPS hoje. Os motivos estão em `proposal.md`.

## Goals / Non-Goals

**Goals:**
- Reduzir a chance de força bruta no login e de enumeração de CPF pela rota pública.
- Impedir que o CPF fique legível no banco, sem perder unicidade nem busca.
- Fazer a implantação falhar quando faltar credencial, em vez de subir com padrão.
- Restringir documentação OpenAPI ao desenvolvimento.

**Non-Goals:**
- Revogação de JWT, `AllowedHosts`, digest de imagens, SRI da landing e detalhe do `/health`: fora do escopo desta change.
- Gestão de chaves em cofre externo (KMS). A chave entra por variável de ambiente nesta versão.
- Um proxy de TLS dentro do `docker-compose`. O TLS é pré-requisito de implantação, não parte do compose.
- Limite de requisições distribuído entre várias réplicas da API.

## Decisions

**1. Rate limiting com o middleware nativo do ASP.NET (`AddRateLimiter`), particionado por IP.**
Login e consulta por CPF usam políticas de janela fixa separadas, com limites configuráveis. Resposta 429 com `Retry-After`.
- Alternativa descartada: limite no Postgres. Adiciona carga no banco e um contador a manter, sem ganho para o escopo atual.
- Alternativa descartada: pacote externo de rate limiting. Não é necessário, pois o middleware já vem com o framework.
- O IP usado é o da conexão. Atrás de proxy, é preciso configurar `ForwardedHeaders` com a lista de proxies confiáveis; caso contrário, todos os clientes compartilham o mesmo balde. Ver riscos.

**2. HTTPS: redirecionamento e HSTS em ambiente de implantação, TLS terminado no proxy.**
`UseHttpsRedirection` e `UseHsts` são ativados fora de desenvolvimento. O contêiner continua escutando HTTP internamente, porque o proxy é quem encerra o TLS.
- Alternativa descartada: Kestrel com certificado no próprio contêiner. Exige gestão de certificado dentro da imagem e não se encaixa no compose atual.

**3. Swagger e OpenAPI condicionados a `IsDevelopment()`.**
Um único `if` em `Program.cs` controla `UseSwaggerUI` e `MapOpenApi`.

**4. Credenciais sem padrão no compose.**
As variáveis `POSTGRES_PASSWORD`, `POSTGRES_USER`, `POSTGRES_DB` e `ADMIN_USUARIO` passam a usar a sintaxe `:?` (obrigatórias). A porta do banco deixa de ser publicada no host. O README passa a documentar as variáveis obrigatórias.
- Trade-off: quem rodava o compose sem configurar nada passa a precisar definir as variáveis. Isso é intencional.

**5. Criptografia do CPF com AES-GCM e índice derivado por HMAC-SHA256.**
- `cpf_criptografado`: CPF cifrado com AES-256-GCM, usando uma chave de 32 bytes vinda de `CPF_CHAVE_CRIPTOGRAFIA`. Cada valor recebe um nonce aleatório.
- `cpf_indice`: HMAC-SHA256 dos 11 dígitos, com chave separada (`CPF_CHAVE_INDICE`). Tem índice único, e é com ele que a unicidade e a busca por CPF são feitas. Como o AES-GCM usa nonce aleatório, cifrar não serve para busca direta.
- A coluna `cpf` em texto claro não é removida pela migração EF. Ela é removida pelo passo de dados da decisão 6, depois da conversão.
- Alternativa descartada: `pgcrypto` no banco. A chave ficaria no mesmo lugar dos dados, o que anula a proteção contra quem acessa o banco.
- Alternativa descartada: hash simples (SHA-256) do CPF. CPF tem espaço pequeno e é vulnerável a dicionário; a chave no HMAC resolve isso.
- `Cpf` (domínio) continua validando o dígito verificador e expondo `Mascarado()` e `Formatado()`. A criptografia fica na configuração de persistência, por um conversor, para o domínio não conhecer a chave.

**6. Migração de dados em duas etapas.**
A migração EF cria as colunas novas e o índice único de `cpf_indice`. Para que novos leitores possam ser gravados antes da remoção de `cpf`, a migração também torna `cpf` anulável; as colunas novas são criadas anuláveis e só passam a obrigatórias no passo de dados. Em seguida, um passo de aplicação, executado uma vez na inicialização antes de atender requisições, preenche `cpf_criptografado` e `cpf_indice` a partir de `cpf`, confere a contagem e então remove `cpf`. Fazer isso em SQL puro exigiria a chave dentro do banco, o que a decisão 5 descarta.

## Risks / Trade-offs

- **Perda de chave = perda de dados.** Se `CPF_CHAVE_CRIPTOGRAFIA` for perdida, os CPFs não são recuperáveis. → Mitigação: documentar a chave como segredo de backup obrigatório; falhar na inicialização se a chave estiver ausente ou com tamanho errado.
- **Trocar as chaves invalida o índice.** → Mitigação: a rotação não faz parte desta change; fica registrada como trabalho futuro.
- **Rate limit por IP atrás de proxy sem `ForwardedHeaders`** faz todos os clientes compartilharem um balde. → Mitigação: configurar os proxies confiáveis explicitamente, com teste de integração que confirma o IP de origem.
- **Limite em memória não é compartilhado entre réplicas.** Com N réplicas, o limite efetivo cresce N vezes. → Mitigação: a implantação atual é de uma réplica; o limite é registrado como limitação.
- **Remover a porta do banco** quebra quem roda a API fora do contêiner, como o README sugere. → Mitigação: atualizar o README para apontar a conexão ao banco pela rede do compose ou por um override local.
- **Migração em produção pode falhar no meio.** → Mitigação: o passo de dados roda dentro de uma transação; a remoção de `cpf` só acontece depois da conversão completa e verificada.

## Migration Plan

1. Aplicar a migração EF que adiciona `cpf_criptografado` e `cpf_indice` (ainda sem remover `cpf`).
2. Subir a nova versão com as chaves definidas. O passo de dados preenche as colunas novas, valida a contagem de leitores e só então remove `cpf`, tudo em uma transação.
3. Rollback: reverter a versão da aplicação e restaurar o banco a partir do backup feito antes do passo 2. A migração de dados não é reversível sem a chave, então o backup é obrigatório.
4. Ativar HTTPS/HSTS somente depois que o proxy de TLS estiver no ar, para não quebrar o acesso.

## Resultado da verificação

Suíte executada com `dotnet test backend/Tomia.slnx` na branch `change-07-hardening-seguranca`, após a última alteração de código:

| Projeto | Aprovados | Com falha | Total |
| --- | --- | --- | --- |
| Tomia.UnitTests | 159 | 0 | 159 |
| Tomia.IntegrationTests | 79 | 0 | 79 |

Os testes de integração usam PostgreSQL real via Testcontainers. Os cenários de `docker-compose.yml` são validados por `ComposeIntegracaoTests`, com `docker compose config`.

Verificação manual complementar: a stack foi subida com `docker compose` em um projeto temporário. A conversão do CPF de um leitor legado rodou no startup, a consulta pública encontrou o leitor convertido (200), o cadastro cifrado respondeu 201 e a duplicata 409, a documentação respondeu 404 em implantação, e o login bloqueou a sexta tentativa com 429 e `Retry-After`.
