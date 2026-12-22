# Tasks

## 1. Auditoria da arquitetura

- [ ] 1.1 Listar as referências entre projetos e os `using` de `Infrastructure` dentro de `Domain` e `Application`; registrar as violações na seção "Auditoria" de `design.md`. Verificar: a seção contém a lista com caminho de arquivo de cada violação.
- [ ] 1.2 Confirmar que a suíte atual passa antes de qualquer alteração. Verificar: `dotnet test backend/Tomia.slnx` sem falhas.

## 2. Portas e adaptadores

- [ ] 2.1 Mover as interfaces de repositório para `Application` e ajustar as implementações em `Infrastructure`. Verificar: `dotnet build` sem erros e `Domain` sem referência a `Infrastructure`.
- [ ] 2.2 Mover as interfaces de serviços externos (autenticação por token, relógio) para `Application`. Verificar: `dotnet build` sem erros.
- [ ] 2.3 Remover do `Domain` qualquer dependência de EF Core ou de ASP.NET. Verificar: `dotnet build` e revisão do `Domain.csproj`.

## 3. Testes unitários dos fluxos críticos

- [ ] 3.1 Testes de empréstimo: prazo, limite de exemplares e status atrasado. Verificar: `dotnet test --filter Emprestimos` passa.
- [ ] 3.2 Testes de devolução e de fila de reserva: atendimento na ordem de chegada e expiração. Verificar: `dotnet test --filter Reservas` passa.
- [ ] 3.3 Testes de autenticação: credenciais válidas, inválidas e variável de administrador ausente. Verificar: `dotnet test --filter Autenticacao` passa.

## 4. Testes de integração dos endpoints críticos

- [ ] 4.1 Teste de integração do fluxo cadastro de livro, cadastro de leitor, empréstimo, devolução e reserva. Verificar: `dotnet test tests/Tomia.IntegrationTests` passa com PostgreSQL.
- [ ] 4.2 Teste de que a aplicação inicializa com as portas registradas. Verificar: o mesmo teste de integração passa.

## 5. Fechamento

- [ ] 5.1 Confirmar que nenhuma asserção da suíte existente foi alterada para fazê-la passar. Verificar: revisão do diff de `backend/tests`.
- [ ] 5.2 Atualizar o README com a estrutura de camadas e a regra de dependência. Verificar: revisão do diff do README.
