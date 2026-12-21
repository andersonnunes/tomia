# Proposal

## Why

O fluxo central da biblioteca começa no cadastro: sem livros, exemplares e leitores cadastrados, não há empréstimo, devolução nem reserva. Esta change cobre o cadastro e o controle de estoque de exemplares, que são pré-requisitos dos demais fluxos.

## What Changes

- Cadastro, consulta, atualização e remoção de livros (título, autor, ISBN).
- Cadastro de exemplares físicos vinculados a cada livro, com estado de disponibilidade.
- Cadastro, consulta, atualização e remoção de leitores, identificados por CPF.
- Validação de CPF e de ISBN na entrada dos dados.
- Listagem e detalhamento de livros e de leitores; os exemplares aparecem no detalhamento do livro.

## Capabilities

### New Capabilities
- `catalogo-livros`: cadastro de livros e de exemplares físicos, com controle de disponibilidade (estoque).
- `cadastro-leitores`: cadastro de leitores identificados por CPF, com validação do documento.

### Modified Capabilities
- Nenhuma.

## Impact

- Módulos de domínio para Livro, Exemplar e Leitor, com o agregado Exemplar e a linguagem ubíqua.
- Endpoints CRUD administrativos, que dependem da autenticação definida em `02-autenticacao-jwt-admin`.
- Depende da estrutura de `01-base-backend-infra`.
- Fora do escopo: CNPJ de leitor (pendente de confirmação no enunciado oficial) e o fluxo de orçamento com serviços e insumos.
