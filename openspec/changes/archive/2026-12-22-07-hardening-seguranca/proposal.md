# Proposal

## Why

O scan de código do back-end e do `docker-compose` identificou riscos que expõem a biblioteca a acesso indevido em uma implantação real: credenciais padrão do banco publicadas na rede, login do administrador sem limite de tentativas, dados pessoais (CPF) armazenados em texto claro, rota pública de consulta que permite enumerar leitores, documentação e tráfego sem TLS. A correção precisa entrar agora, antes de qualquer implantação fora do ambiente de desenvolvimento.

Premissas assumidas para o escopo (não confirmadas com o usuário, registradas para revisão):
- Escopo limitado às recomendações prioritárias 1 a 7 do relatório. Os itens de baixa severidade (revogação de JWT, `AllowedHosts`, digest de imagens, SRI da landing, `/health` com detalhe) ficam fora desta change.
- O limite de tentativas de login e o limite da consulta por CPF usam uma política simples em memória da API, sem infraestrutura externa.

## What Changes

- Remover os valores padrão de credenciais do `docker-compose.yml` (senha do PostgreSQL e usuário/senha do administrador) e deixar de publicar a porta do PostgreSQL no host.
- Aplicar limite de tentativas no `POST /auth/login`, respondendo 429 após repetidas falhas por janela de tempo.
- Exigir que o usuário administrador seja configurado explicitamente, sem o padrão `admin`.
- Exigir HTTPS na API (redirecionamento e HSTS) e documentar o proxy de TLS obrigatório para implantação.
- Expor Swagger UI e OpenAPI apenas no ambiente de desenvolvimento. **BREAKING** para quem consome a documentação em produção.
- Criptografar o CPF em repouso no banco, mantendo a unicidade e a busca por CPF por meio de um índice derivado (HMAC).
- Aplicar limite de requisições à consulta pública do leitor por CPF, sem alterar o contrato de resposta (404 para CPF não cadastrado).

## Capabilities

### New Capabilities

Nenhuma. Todas as mudanças de comportamento alteram capacidades já existentes.

### Modified Capabilities

- `autenticacao-admin`: emissão de token passa a ter limite de tentativas de login e exige configuração explícita do usuário administrador.
- `infraestrutura-api`: documentação OpenAPI restrita ao desenvolvimento; API passa a exigir HTTPS; configuração de implantação não aceita credenciais padrão.
- `emprestimo`: a consulta pública do leitor passa a ter limite de requisições por origem.
- `cadastro-leitores`: o CPF passa a ser armazenado criptografado em repouso, com unicidade preservada por índice derivado.

## Impact

- **Código:** `backend/src/Api/Program.cs` (Swagger condicional, HTTPS, rate limiting), `backend/src/Api/Autenticacao/*` (limite de login, configuração do admin), `backend/src/Api/Emprestimos/RotasEmprestimo.cs` (limite da consulta), `backend/src/Application/Autenticacao/ConfiguracaoAutenticacao.cs`, `backend/src/Infrastructure/Persistence/Configuracoes/LeitorConfiguracao.cs` e `Domain/Catalogo/Cpf.cs` (criptografia e índice).
- **Banco:** nova migração que converte o CPF existente para o formato criptografado e cria o índice derivado. Exige plano de migração para dados já existentes.
- **Implantação:** `docker-compose.yml` passa a exigir variáveis de banco; quem sobe o ambiente precisa definir as credenciais. Proxy de TLS passa a ser pré-requisito de produção.
- **Dependências:** possivelmente nenhuma nova; o rate limiting usa o middleware do ASP.NET.
- **Testes:** testes de integração de autenticação, consulta por CPF e persistência do leitor precisam ser atualizados.
