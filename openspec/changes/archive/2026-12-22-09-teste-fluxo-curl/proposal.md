# Proposal

## Why

Hoje a validação do fluxo completo da API (cadastro, empréstimo, devolução, reserva e consultas) depende de testes de integração em .NET, que exigem Docker e a SDK instalada. Falta um roteiro executável, em `curl`, que exercite a API já no ar, como um avaliador ou um operador faria, e que diga com clareza em qual passo algo falhou.

## What Changes

- Novo script `scripts/teste-fluxo-curl.sh` que percorre o fluxo feliz completo: health, login, cadastro de livro e exemplar, cadastro de leitor, empréstimo, consulta pública, devolução, tempo médio e reserva (consulta, retirada ou cancelamento).
- Casos negativos esperados: login inválido (401), empréstimo com ids inexistentes (404) e limite de requisições do login (429), sem repetir o estouro de cota várias vezes.
- Configuração por variáveis de ambiente (`BASE_URL`, `ADMIN_USUARIO`, `ADMIN_SENHA`), sem credenciais no repositório.
- Dados únicos a cada execução (ISBN e CPF válidos gerados), para que a execução seja repetível sem reset do banco.
- Saída por passo com status esperado versus obtido, e código de saída diferente de zero na primeira falha.
- Nenhuma alteração em `backend/`. Nenhuma mudança de comportamento da API.

## Capabilities

### New Capabilities
- Nenhuma. O script é ferramenta de verificação, não comportamento do sistema.

### Modified Capabilities
- Nenhuma. Nenhum requisito existente muda.

`skip_specs: true` é declarado em `.openspec.yaml` porque a change é só de tooling.

## Impact

- Código: novo `scripts/teste-fluxo-curl.sh`. Nenhuma alteração em `backend/src` ou `backend/tests`.
- Documentação: uma seção curta no `README.md` indicando como executar o script (a ser feita na implementação).
- Dependências: `bash`, `curl` e `jq` na máquina que executa o script. Nenhuma dependência nova no back-end.
- Ambiente: exige a API no ar com `ASPNETCORE_ENVIRONMENT=Development` quando acessada por HTTP local.
- Configuração: `.env.example` novo, com as variáveis do compose e valores vazios. `.env` entra no `.gitignore`.
- Compose: `docker-compose.yml` passa a definir `ASPNETCORE_ENVIRONMENT: Development` no serviço `api`, por decisão do responsável pelo projeto. Isso desliga o redirecionamento HTTPS, o HSTS e a ocultação da documentação definidos na change 07. Em implantação, essa linha deve ser removida.
