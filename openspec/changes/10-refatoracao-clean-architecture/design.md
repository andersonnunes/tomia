# Design

## Contexto

O backend é um projeto .NET com quatro camadas (`Api`, `Application`, `Domain`, `Infrastructure`) e dois projetos de teste (`Tomia.UnitTests` e `Tomia.IntegrationTests`). O objetivo é aproximar o código da regra de dependência da Arquitetura Limpa: o núcleo (`Domain` e as portas de `Application`) não conhece EF Core, ASP.NET nem SMTP.

## Abordagem

1. **Auditoria primeiro.** Antes de mover código, listar as referências de projeto (`.csproj`) e os `using` de `Infrastructure` dentro de `Domain` e `Application`. A auditoria é registrada aqui, com o resultado observado, antes da primeira alteração.
2. **Portas em Application.** Interfaces de repositório e de serviços externos ficam em `Application`; implementações em `Infrastructure/Persistence` continuam como adaptadores. A injeção de dependências é o único lugar que conhece as duas pontas (`Api`).
3. **Testes por fluxo crítico.** Unitários cobrem regras (prazo de empréstimo, fila de reserva, validação de credenciais). Integração cobre a sequência HTTP com banco real, usando o `Tomia.IntegrationTests` já existente.
4. **Sem mudança de contrato.** Rotas, códigos HTTP, formatos de resposta e migrações permanecem iguais. Se a auditoria revelar que um contrato precisa mudar, a mudança sai desta change e vira outra.

## Auditoria

_Preenchida durante a execução da tarefa 1.1._

## Decisões

- Refatoração em pequenos passos, com a suíte verde a cada passo, em vez de uma reescrita.
- Não introduzir MediatR nem biblioteca extra de arquitetura: o padrão de portas e casos de uso basta para o tamanho do projeto.

## Riscos

- Mover interfaces pode alterar a ordem de registro de serviços. Mitigação: os testes de integração cobrem a inicialização da aplicação.
