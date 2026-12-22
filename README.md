<p align="center">
  <img src="assets/tomia-logo.svg" alt="tomia" width="500">
</p>

# tomia

Back-end da biblioteca pública do desafio FIAP: catálogo de livros, leitores, autenticação JWT para administradores, empréstimo/devolução e reserva de livros.

Página pública de apresentação: https://andersonnunes.github.io/tomia/

## Planejamento

O escopo está organizado em seis changes do OpenSpec, em `openspec/changes/`:

0. `00-landing-page-github-pages`
1. `01-base-backend-infra`
2. `02-autenticacao-jwt-admin`
3. `03-catalogo-livros-leitores`
4. `04-emprestimo-devolucao`
5. `05-reserva-livros`

## Pré-requisitos

- Docker com Docker Compose (execução e testes de integração)
- .NET SDK 11 (apenas para build, testes e comandos `dotnet` locais)

## Execução

Antes de subir, defina as variáveis obrigatórias (veja a tabela abaixo). O compose recusa iniciar sem elas e indica a variável ausente. Na raiz do projeto:

```bash
docker compose up --build
```

Sobe a API e o PostgreSQL 17. A API escuta na porta 8080 em HTTP, atrás de um proxy de TLS: em implantação, requisições HTTP são redirecionadas para HTTPS (veja [Implantação e HTTPS](#implantação-e-https)). Endpoints:

- Saúde: `curl https://<host>/health` (200 com o banco acessível, 503 caso contrário)
- Documentação Swagger UI e OpenAPI: **somente em desenvolvimento** (`ASPNETCORE_ENVIRONMENT=Development`). Em implantação respondem 404.

Para parar, use `docker compose down`. Os dados ficam no volume nomeado `tomia-db-data` e sobrevivem a `down`/`up`. Use `docker compose down -v` apenas se quiser apagar o banco.

### Variáveis de ambiente

| Variável | Obrigatória | Descrição |
| --- | --- | --- |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Sim (compose) | Banco e credenciais do PostgreSQL. Sem padrão: o compose não sobe sem elas. |
| `JWT_SEGREDO` | Sim | Segredo de assinatura do JWT, com pelo menos 32 bytes. |
| `JWT_VALIDADE_MINUTOS` | Não | Validade do token em minutos. Padrão: 60. |
| `ADMIN_USUARIO`, `ADMIN_SENHA` | Sim | Credenciais do administrador. Sem padrão: não existe usuário `admin` implícito. |
| `CPF_CHAVE_CRIPTOGRAFIA` | Sim | Chave AES-256 de 32 bytes em Base64 (`openssl rand -base64 32`), que cifra o CPF no banco. **Se for perdida, os CPFs não são recuperáveis.** Guarde como segredo de backup obrigatório. |
| `CPF_CHAVE_INDICE` | Sim | Chave HMAC de 32 bytes em Base64, separada da anterior. Ela gera o índice de unicidade e busca por CPF. Trocá-la invalida a busca por CPF. |
| `ProxiesConfiaveis__0`, `ProxiesConfiaveis__1`, … | Não | IPs dos proxies de TLS confiáveis. Só esses proxies têm o cabeçalho `X-Forwarded-For` aceito. Sem nenhum, o cabeçalho é ignorado. |
| `DATABASE_CONNECTION_STRING` | Sim (API fora do compose) | String de conexão Npgsql. O compose a monta a partir de `POSTGRES_*`. |

Para gerar as chaves: `openssl rand -base64 32`. Mantenha `CPF_CHAVE_CRIPTOGRAFIA` e `CPF_CHAVE_INDICE` fora do repositório.

## Banco de dados

O compose **não publica** a porta do PostgreSQL no host. O banco só é acessível pelos contêineres da stack. Para abrir um shell dentro do contêiner:

```bash
docker compose exec db psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"
```

Para rodar migrações ou a API fora do contêiner, publique a porta **somente em loopback** com um arquivo local que não vai para o repositório, por exemplo `docker-compose.local.yml`:

```yaml
services:
  db:
    ports:
      - "127.0.0.1:5432:5432"
```

Suba com `docker compose -f docker-compose.yml -f docker-compose.local.yml up -d db`. Como o arquivo é passado com `-f`, ele não é carregado automaticamente.

## Migrações

O esquema é versionado com migrações do EF Core e **não é aplicado automaticamente** na inicialização. Aplique-as antes de subir uma versão nova. Com a porta publicada e as variáveis definidas (a API valida a configuração também para as ferramentas do EF):

```bash
cd backend
dotnet tool restore
DATABASE_CONNECTION_STRING="Host=localhost;Port=5432;Database=$POSTGRES_DB;Username=$POSTGRES_USER;Password=$POSTGRES_PASSWORD" \
  dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

Para criar uma nova migração, use `dotnet ef migrations add <Nome> --project src/Infrastructure --startup-project src/Api --output-dir Persistence/Migrations` com as mesmas variáveis definidas.

### Conversão do CPF (change 07)

Os CPFs que já estavam em texto claro são convertidos pelo passo de dados da inicialização da API, antes de ela atender requisições. A conversão roda em uma única transação: preenche `cpf_criptografado` e `cpf_indice`, confere a contagem de leitores e só então remove a coluna `cpf`. Se qualquer etapa falhar, nada é alterado e a API não sobe. A conversão é idempotente: em um banco já convertido, não faz nada.

Procedimento de atualização:

1. Faça backup do banco.
2. Aplique as migrações (`dotnet ef database update`, acima).
3. Suba a nova versão com as chaves `CPF_CHAVE_CRIPTOGRAFIA` e `CPF_CHAVE_INDICE` definidas.

A reversão depende de backup: depois da conversão, o CPF só pode ser recuperado com a chave. Se o banco estiver indisponível na inicialização, a API **não sobe** (encerra com erro indicando o banco). Ela só começa a atender requisições depois que a conversão roda. Quando o banco cai depois de a API já estar no ar, `/health` responde 503.

## Implantação e HTTPS

- **O TLS termina em um proxy reverso** (nginx, Caddy, load balancer ou similar). Ter esse proxy no ar é pré-requisito de implantação. A API escuta HTTP na porta 8080 dentro do contêiner. Fora de desenvolvimento, ela redireciona HTTP para HTTPS (307) e envia HSTS.
- O proxy deve repassar `X-Forwarded-For` e `X-Forwarded-Proto`, e o IP dele deve estar em `ProxiesConfiaveis`. Sem isso, a API vê o IP do proxy como cliente e todos os clientes dividem o mesmo limite de requisições.
- Ative o redirecionamento HTTPS só depois que o proxy estiver no ar, para não quebrar o acesso.
- **Mudança incompatível:** a documentação OpenAPI e o Swagger UI só existem em desenvolvimento. Quem consumia `/swagger` ou `/openapi/v1.json` em implantação passa a receber 404.

## Limites de requisição

Os limites são por IP de origem e ficam na seção `RateLimiting` do `appsettings.json` (ou em variáveis como `RateLimiting__Login__Limite`):

- `POST /auth/login`: 5 tentativas a cada 900 segundos. Acima do limite, responde 429 com `Retry-After`, sem avaliar a senha.
- `GET /consulta/emprestimos`: 30 consultas a cada 60 segundos. Acima do limite, responde 429 sem consultar o CPF.

Os contadores ficam em memória, então o limite vale para uma única réplica da API. Com várias réplicas, o limite efetivo cresce com o número delas.

## Desenvolvimento local sem proxy de TLS

Em modo de produção, a API exige HTTPS. O `docker-compose.yml` do repositório já define `ASPNETCORE_ENVIRONMENT: Development` no serviço `api`, então roda localmente sem proxy. Nesse modo, o redirecionamento HTTPS e o HSTS ficam desligados e a documentação fica disponível. Em implantação, remova essa linha do compose.

## Testes

Na pasta `backend`:

```bash
dotnet test Tomia.slnx
```

- `tests/Tomia.UnitTests`: testes unitários de `Domain` e `Application`. O coverlet falha a execução se a cobertura de linhas agregada dessas camadas ficar abaixo de 80%.
- `tests/Tomia.IntegrationTests`: testes contra PostgreSQL real. Usa Testcontainers, então o Docker precisa estar em execução. Cobre gravação e leitura de registro e as respostas 200 e 503 da rota de saúde.

## Teste do fluxo com curl

`scripts/teste-fluxo-curl.sh` percorre o fluxo completo contra a API já no ar: saúde, login, cadastro de livro, exemplar e leitor, empréstimo, consulta pública, devolução, tempo médio, reserva (criar, consultar, atender e retirar) e os casos negativos (login inválido, 404 de ids inexistentes e de CPF não cadastrado). Cada passo imprime o status esperado e o obtido, e o script sai com código diferente de zero na primeira falha.

Pré-requisitos: `bash`, `curl` e `jq` na máquina que executa o script.

Variáveis:

- `BASE_URL`: endereço da API. Padrão `http://localhost:8080`.
- `ADMIN_USUARIO` e `ADMIN_SENHA`: credenciais do administrador, obrigatórias. Não ficam no repositório; use os valores definidos no seu `.env` local.
- `TESTAR_LIMITE_LOGIN=1`: opcional. Executa o teste de limite de login (429). Ele consome a cota de 5 tentativas a cada 900 segundos do IP, então não deixe para rodá-lo logo depois de outra execução.

Execução, na raiz do projeto, com a API no ar:

```bash
export ADMIN_USUARIO="seu-usuario-admin"
export ADMIN_SENHA="sua-senha-admin"
BASE_URL=http://localhost:8080 scripts/teste-fluxo-curl.sh
```

Observações:

- Para HTTP local, a API precisa rodar com `ASPNETCORE_ENVIRONMENT=Development` (veja [Desenvolvimento local sem proxy de TLS](#desenvolvimento-local-sem-proxy-de-tls)). Fora de desenvolvimento, o HTTP é redirecionado para HTTPS e o `curl` não segue o redirecionamento, então o passo de saúde falha.
- Cada execução cria livro, exemplar, leitores e empréstimos novos, com ISBN e CPF válidos gerados na hora. Por isso pode ser repetida sem resetar o banco. Os dados ficam no banco; `docker compose down -v` os apaga.
- Cada execução faz duas tentativas de login (uma válida e uma com senha errada) e duas consultas públicas por CPF (uma do fluxo e uma do caso 404). Isso fica dentro dos [limites de requisição](#limites-de-requisição) para uma execução, mas rodar o script várias vezes seguidas pode esgotar a cota de login da janela de 900 segundos.

## Empréstimo e devolução

Rotas administrativas (exigem token JWT): `POST /emprestimos` (201), `POST /emprestimos/devolucoes` (200), `GET /emprestimos/tempo-medio` (200). A consulta do leitor é pública: `GET /consulta/emprestimos?cpf=...`.

Regras padrão, configuráveis na seção `Emprestimo` do `appsettings.json` (sem alteração de código): prazo de 14 dias e limite de 3 empréstimos ativos por leitor. Um leitor com empréstimo atrasado não pode pegar novo empréstimo (422). Essas regras são premissas, pois o enunciado não as define.

- **Status atrasado:** é calculado na leitura, a partir da data prevista e da data atual do servidor. O atraso não é gravado e não há multa nesta versão.
- **Limitação da consulta por CPF:** a rota não tem autenticação. Quem conhece um CPF cadastrado consegue ver os empréstimos desse leitor, e um CPF não cadastrado responde 404, o que permite enumerar leitores. A limitação foi aceita no MVP; a alternativa seria um token de leitor, mais complexo do que o escopo justifica. Desde a change 07, o CPF fica cifrado no banco e a consulta tem limite de requisições por IP (veja [Limites de requisição](#limites-de-requisição)). Isso dificulta a enumeração, mas não a elimina.

## Documentação DDD

O modelo de domínio está em `ddd/`: o Event Storming dos fluxos de cadastro, empréstimo, devolução e reserva, o diagrama e a descrição dos agregados, e o glossário da linguagem ubíqua. Comece pelo [índice da documentação DDD](ddd/README.md).

## Relatório de vulnerabilidades

A análise de vulnerabilidades das dependências do back-end, com a ferramenta usada, o commit analisado e o tratamento de cada achado, está em [docs/relatorio-vulnerabilidades.md](docs/relatorio-vulnerabilidades.md).

## Arquitetura

Monolito em camadas, em `backend/`:

- `src/Api`: ASP.NET Core Web API. Expõe as rotas, a documentação OpenAPI/Swagger UI e a rota de saúde.
- `src/Application`: casos de uso. Depende apenas de `Domain`.
- `src/Domain`: regras de negócio. Não referencia EF Core nem ASP.NET Core.
- `src/Infrastructure`: persistência com EF Core e o provedor Npgsql, além das migrações.

Dependências: `Api` → `Infrastructure` → `Application` → `Domain`.

### Por que PostgreSQL

Os agregados (Livro, Exemplar, Leitor, Empréstimo e Reserva) são relacionais e têm integridade referencial. O fluxo de empréstimo exige que dois leitores não peguem o mesmo exemplar disponível, o que se resolve com transação e bloqueio de linha (`SELECT ... FOR UPDATE`). SQLite tem concorrência de escrita limitada e fica dentro do contêiner da aplicação. MongoDB tornaria a consistência do estoque mais complexa do que em uma transação SQL. Detalhes no design da change `01-base-backend-infra`.
