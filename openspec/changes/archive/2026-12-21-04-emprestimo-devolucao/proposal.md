# Proposal

## Why

Empréstimo e devolução são o núcleo do domínio da biblioteca e o principal uso do sistema. O enunciado pede o agregado Emprestimo, status que mudam sozinhos conforme as ações, consulta do leitor via API e monitoramento do tempo médio de execução.

## What Changes

- Agregado Emprestimo, ligado a um Leitor e a um Exemplar disponível.
- Operação de empréstimo, que marca o exemplar como emprestado.
- Operação de devolução, que libera o exemplar e fecha o empréstimo.
- Status do empréstimo (ativo, devolvido, atrasado) atualizado automaticamente conforme as ações e a data de devolução.
- Consulta do leitor via API: seus empréstimos ativos e histórico.
- Indicador de tempo médio de empréstimo (dias entre empréstimo e devolução), disponível para consulta administrativa.

## Capabilities

### New Capabilities
- `emprestimo`: ciclo de empréstimo e devolução, status automático, consulta do leitor e tempo médio de empréstimo.

### Modified Capabilities
- Nenhuma.

## Impact

- Agregado Emprestimo no domínio, usando Exemplar e Leitor de `03-catalogo-livros-leitores`.
- Endpoints de empréstimo e devolução (administrativos) e de consulta do leitor (público).
- Depende de `03-catalogo-livros-leitores` e de `02-autenticacao-jwt-admin`.
- Não depende da implementação de `05-reserva-livros`, mas a devolução deve permitir que 05 mude o destino do exemplar (reservado em vez de disponível). Os estados `reservado` e a regra de reserva são de 05.
- Regras como prazo de devolução e limite de empréstimos por leitor são premissas (ver design).
