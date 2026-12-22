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

Na raiz do projeto:

```bash
docker compose up --build
```

Sobe a API e o PostgreSQL 17. A API fica disponível em `http://localhost:8080`:

- Saúde: `curl http://localhost:8080/health` (200 com o banco acessível, 503 caso contrário)
- Documentação Swagger UI: `http://localhost:8080/swagger/index.html`
- Documento OpenAPI: `http://localhost:8080/openapi/v1.json`

Para parar, use `docker compose down`. Os dados ficam no volume nomeado `tomia-db-data` e sobrevivem a `down`/`up`. Use `docker compose down -v` apenas se quiser apagar o banco.

### Variáveis de ambiente

| Variável | Obrigatória | Descrição |
| --- | --- | --- |
| `DATABASE_CONNECTION_STRING` | Sim | String de conexão Npgsql. Sem ela, a API encerra na inicialização com mensagem indicando a variável ausente. |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Não | Usadas pelo `docker-compose.yml`. Padrão: `tomia` para os três. |

O compose publica o PostgreSQL em `localhost:5432`, o que permite rodar migrações e a API fora do contêiner.

## Migrações

O esquema é versionado com migrações do EF Core. Para aplicá-las no banco:

```bash
cd backend
dotnet tool restore
DATABASE_CONNECTION_STRING="Host=localhost;Port=5432;Database=tomia;Username=tomia;Password=tomia" \
  dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

Para criar uma nova migração, use `dotnet ef migrations add <Nome> --project src/Infrastructure --startup-project src/Api --output-dir Persistence/Migrations` com a mesma variável definida.

## Testes

Na pasta `backend`:

```bash
dotnet test Tomia.slnx
```

- `tests/Tomia.UnitTests`: testes unitários de `Domain` e `Application`. O coverlet falha a execução se a cobertura de linhas agregada dessas camadas ficar abaixo de 80%.
- `tests/Tomia.IntegrationTests`: testes contra PostgreSQL real. Usa Testcontainers, então o Docker precisa estar em execução. Cobre gravação e leitura de registro e as respostas 200 e 503 da rota de saúde.

## Empréstimo e devolução

Rotas administrativas (exigem token JWT): `POST /emprestimos` (201), `POST /emprestimos/devolucoes` (200), `GET /emprestimos/tempo-medio` (200). A consulta do leitor é pública: `GET /consulta/emprestimos?cpf=...`.

Regras padrão, configuráveis na seção `Emprestimo` do `appsettings.json` (sem alteração de código): prazo de 14 dias e limite de 3 empréstimos ativos por leitor. Um leitor com empréstimo atrasado não pode pegar novo empréstimo (422). Essas regras são premissas, pois o enunciado não as define.

- **Status atrasado:** é calculado na leitura, a partir da data prevista e da data atual do servidor. O atraso não é gravado e não há multa nesta versão.
- **Limitação da consulta por CPF:** a rota não tem autenticação. Quem conhece um CPF cadastrado consegue ver os empréstimos desse leitor, e um CPF não cadastrado responde 404, o que permite enumerar leitores. A limitação foi aceita no MVP; a alternativa seria um token de leitor, mais complexo do que o escopo justifica.

## Documentação DDD

O modelo de domínio está em `ddd/`: o Event Storming dos fluxos de cadastro, empréstimo, devolução e reserva, o diagrama e a descrição dos agregados, e o glossário da linguagem ubíqua. Comece pelo [índice da documentação DDD](ddd/README.md).

## Arquitetura

Monolito em camadas, em `backend/`:

- `src/Api`: ASP.NET Core Web API. Expõe as rotas, a documentação OpenAPI/Swagger UI e a rota de saúde.
- `src/Application`: casos de uso. Depende apenas de `Domain`.
- `src/Domain`: regras de negócio. Não referencia EF Core nem ASP.NET Core.
- `src/Infrastructure`: persistência com EF Core e o provedor Npgsql, além das migrações.

Dependências: `Api` → `Infrastructure` → `Application` → `Domain`.

### Por que PostgreSQL

Os agregados (Livro, Exemplar, Leitor, Empréstimo e Reserva) são relacionais e têm integridade referencial. O fluxo de empréstimo exige que dois leitores não peguem o mesmo exemplar disponível, o que se resolve com transação e bloqueio de linha (`SELECT ... FOR UPDATE`). SQLite tem concorrência de escrita limitada e fica dentro do contêiner da aplicação. MongoDB tornaria a consistência do estoque mais complexa do que em uma transação SQL. Detalhes no design da change `01-base-backend-infra`.
