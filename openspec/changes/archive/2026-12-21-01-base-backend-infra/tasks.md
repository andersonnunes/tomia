# Tasks

## 1. Estrutura do projeto

- [x] 1.1 Criar a solução .NET com projetos por camada (`Api`, `Application`, `Domain`, `Infrastructure`) e verificar que `dotnet build` compila sem código de negócio.
- [x] 1.2 Ler conexão com o banco e segredos de variáveis de ambiente e verificar que a aplicação encerra com mensagem clara quando a variável de conexão está ausente.
- [x] 1.3 Configurar coverlet com limite de 80% para os projetos `Domain` e `Application` e verificar que `dotnet test` falha abaixo do limite.

## 2. Persistência

- [x] 2.1 Configurar o DbContext com Npgsql e migrações do EF Core, e verificar que `dotnet ef database update` aplica a migração inicial em banco vazio.
- [x] 2.2 Escrever teste de integração com xUnit e Testcontainers contra PostgreSQL real que grava e lê um registro, e verificar que o teste passa.

## 3. Documentação e saúde

- [x] 3.1 Expor OpenAPI e Swagger UI e verificar que a interface abre na rota de documentação.
- [x] 3.2 Implementar a rota de saúde e escrever testes para os casos 200 (banco acessível) e 503 (banco indisponível), verificando que ambos passam.

## 4. Execução em contêiner

- [x] 4.1 Criar Dockerfile multi-stage (imagem SDK para build, imagem ASP.NET runtime para execução) e verificar que a imagem é construída sem erros.
- [x] 4.2 Criar docker-compose com aplicação, PostgreSQL e volume nomeado, e verificar que `docker compose up` deixa a rota de saúde respondendo 200.
- [x] 4.3 Verificar que os dados persistem após `docker compose down` seguido de `docker compose up`.

## 5. Documentação do projeto

- [x] 5.1 Escrever o README com execução, testes, arquitetura e justificativa do PostgreSQL, e verificar que os comandos do README rodam como escritos.
