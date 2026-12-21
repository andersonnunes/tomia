# Proposal

## Why

As APIs administrativas da biblioteca (cadastros, estoque, relatórios) não podem ficar abertas. O enunciado exige autenticação JWT nessas rotas, e a regra precisa valer antes de qualquer change de domínio expor operações administrativas.

## What Changes

- Emissão de token JWT para usuários administrativos.
- Validação do token em todas as rotas administrativas, com resposta 401 quando ausente ou inválido.
- Rotas de consulta pública do leitor de empréstimos (definida em `04-emprestimo-devolucao`) e, se assim decidido em `05-reserva-livros`, de reservas.

## Capabilities

### New Capabilities
- `autenticacao-admin`: autenticação JWT das APIs administrativas e regras de acesso às rotas protegidas.

### Modified Capabilities
- Nenhuma.

## Impact

- Módulo de autenticação na camada de aplicação e um filtro/middleware de validação na camada de API.
- Segredo do JWT via variável de ambiente, configurada no docker-compose.
- Depende da estrutura de `01-base-backend-infra`.
- Fora do escopo: cadastro de usuários administrativos com perfis diferentes (o MVP assume um perfil administrativo).
