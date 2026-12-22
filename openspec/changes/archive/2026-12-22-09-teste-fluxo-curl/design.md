# Design

## Context

A API expõe as rotas de livros, exemplares, leitores, empréstimos, consulta do leitor e reservas (ver `backend/src/Api/*/Rotas*.cs`). O login (`POST /auth/login`) tem limite de 5 tentativas a cada 900 s, e a consulta pública por CPF tem limite de 30 a cada 60 s, por IP (ver README, "Limites de requisição"). Em produção o HTTP responde 307 para HTTPS, e a documentação OpenAPI só existe em desenvolvimento. Não há rota de reset do banco, e os dados de teste precisam ser únicos a cada execução. See proposal.md - Why.

## Goals / Non-Goals

**Goals:**
- Um único script que percorre o fluxo feliz e os casos negativos listados em proposal.md, saindo com código diferente de zero na primeira falha.
- Login uma única vez por execução, reaproveitando o token em todas as rotas administrativas.
- Dados gerados por execução, sem colisão com execuções anteriores.

**Non-Goals:**
- Não é teste de carga nem substitui os testes de integração em `backend/tests`.
- Não executa o teste de limite de login (429) por padrão: ele consome a cota de 15 minutos do IP. Fica atrás de uma variável opcional, por exemplo `TESTAR_LIMITE_LOGIN=1`.
- Não sobe a API nem o banco: o script assume a API já no ar.

## Decisions

- **Bash com `set -euo pipefail`, em vez de POSIX `sh`.** Bash é o padrão nos ambientes de desenvolvimento do projeto e facilita arrays e funções de cálculo de dígitos verificadores. Alternativa descartada: `sh` puro, que exigiria mais código para o mesmo resultado.
- **`jq` para ler JSON.** Os ids e tokens vêm em JSON e extraí-los com `sed` é frágil. Alternativa: `python3 -c`, descartada por adicionar um runtime a mais. Com `jq`, o script declara essa dependência e verifica a presença no início.
- **Geração de CPF válido em bash puro.** Os dígitos verificadores são calculados na própria função, para que cada execução use um CPF novo. Alternativa: CPF fixo de teste, descartada porque colide em execuções repetidas e sem reset do banco.
- **Geração de ISBN válido por execução.** O ISBN é gerado com dígito verificador, conforme a validação de `backend/src/Domain/Catalogo/Isbn.cs` (a confirmar na implementação), para não cair em 400 por formato.
- **Uma função por passo, com `esperar STATUS_ESPERADO METODO CAMINHO [dados]`.** Cada chamada imprime o passo, o status esperado e o obtido, e guarda o corpo para extrair ids. Um único ponto de verdade para status e saída.
- **Token guardado em variável.** O login é feito no início. Se ele falhar, o script para com a mensagem da API, sem tentar as rotas seguintes.
- **Configuração por ambiente.** `BASE_URL` (padrão `http://localhost:8080`), `ADMIN_USUARIO` e `ADMIN_SENHA` vêm do ambiente, e o script recusa rodar se faltarem. Nada de credencial no arquivo.

## Risks / Trade-offs

- [Redirecionamento 307 em produção, que quebra o `curl` sem `-L`] → o script aceita `BASE_URL` com HTTPS. Decisão: a comparação explícita do status substitui `--fail-with-body`, porque os casos negativos esperam 4xx; em falha, o script imprime o corpo da resposta. O README indica `ASPNETCORE_ENVIRONMENT=Development` para teste local.
- [Regras de negócio mudarem (prazo, limite de empréstimos) e o script ficar desatualizado] → o script não codifica prazo nem limite; ele só verifica status e campos que a spec de empréstimo já garante.
- [Execuções repetidas acumulam dados no banco] → aceito; os dados são únicos e o README documenta que `docker compose down -v` os apaga.
- [Teste de consulta pública por CPF estourar 30 consultas por minuto se o script for rodado várias vezes seguidas] → uma consulta por execução, sem laço.

## Migration Plan

Não há migração. A entrega é um arquivo novo e uma seção no README. Reverter é remover o arquivo e a seção.

## Open Questions

- Formato exato da reserva de retirada (quem pode retirar e em que estado o exemplar precisa estar) deve ser confirmado na leitura de `openspec/specs/reserva/spec.md` durante a implementação. Não altera a arquitetura do script, só os casos esperados.
