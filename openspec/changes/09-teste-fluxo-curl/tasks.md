# Tasks

## 1. Base do script

- [ ] 1.1 Criar `scripts/teste-fluxo-curl.sh` com `set -euo pipefail`, verificação de `curl` e `jq`, e leitura obrigatória de `ADMIN_USUARIO` e `ADMIN_SENHA`; verificar que o script sai com erro claro quando uma dependência ou variável falta.
- [ ] 1.2 Implementar a função `esperar STATUS_ESPERADO METODO CAMINHO [dados]` que imprime passo, status esperado e obtido, e guarda o corpo; verificar com um comando contra `GET /health` que a linha de saída mostra 200.
- [ ] 1.3 Implementar geradores de CPF válido e de ISBN válido por execução; verificar que dois valores gerados em sequência são diferentes e passam na validação do domínio (`backend/src/Domain/Catalogo/Cpf.cs` e `Isbn.cs`).

## 2. Fluxo feliz

- [ ] 2.1 Adicionar login e cadastro de livro, exemplar e leitor, guardando os ids; verificar que cada passo retorna 201 e que os ids são extraídos com `jq`.
- [ ] 2.2 Adicionar empréstimo, consulta pública por CPF e devolução; verificar que o empréstimo retorna 201, a consulta lista o empréstimo e a devolução retorna 200.
- [ ] 2.3 Adicionar tempo médio e o ciclo de reserva (criar, consultar, retirar ou cancelar conforme `openspec/specs/reserva/spec.md`); verificar os status esperados em cada rota.

## 3. Casos negativos

- [ ] 3.1 Adicionar login com senha errada (401), empréstimo com ids inexistentes (404) e consulta de CPF não cadastrado (404); verificar que cada um retorna o status esperado sem interromper o script.
- [ ] 3.2 Adicionar o teste de limite de login (429), atrás da variável `TESTAR_LIMITE_LOGIN=1`; verificar que, sem a variável, o teste não é executado e que, com ela, a sexta tentativa retorna 429 com `Retry-After`.

## 4. Documentação

- [ ] 4.1 Acrescentar ao `README.md` uma seção curta com pré-requisitos (`curl`, `jq`), variáveis, comando de execução e observação sobre `ASPNETCORE_ENVIRONMENT=Development`; verificar que os comandos da seção rodam como escritos.

## 5. Verificação integrada

- [ ] 5.1 Executar o script completo contra a API no `docker compose` local com `ASPNETCORE_ENVIRONMENT=Development` e confirmar código de saída 0; repetir a execução e confirmar que ela também passa, provando que os dados são únicos.

## Workflow follow-up

- Arquivar a change depois da revisão, com `openspec archive`.
