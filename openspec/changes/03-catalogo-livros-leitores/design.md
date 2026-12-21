# Design

## Context

Base de camadas e banco vem de `01-base-backend-infra`. Autenticação das rotas administrativas vem de `02-autenticacao-jwt-admin`. Esta change cria os agregados Livro, Exemplar e Leitor. Motivação em `proposal.md`.

## Goals / Non-Goals

**Goals:**
- Exemplar como agregado com a regra de disponibilidade (disponível, emprestado) dentro dele.
- Validação de CPF e ISBN no domínio, não só na API.
- Estoque consultável sem varrer todos os empréstimos.

**Non-Goals:**
- Criar ou encerrar empréstimos (fica em `04-emprestimo-devolucao`).
- Fila de reserva (fica em `05-reserva-livros`).
- CNPJ de leitor e orçamento com serviços e insumos: fora do escopo, pendentes do enunciado oficial.

## Decisions

**Exemplar é o agregado de disponibilidade.** O estado `disponível | emprestado | reservado` pertence ao Exemplar. O estado `reservado` é acrescentado pela change `05-reserva-livros`, que o usa na fila. Quem muda o estado é o agregado Emprestimo, por meio de um método de Exemplar que valida a transição. Isso evita que dois fluxos alterem o mesmo campo sem regra.

**Livro e Exemplar em agregados separados.** Livro guarda dados bibliográficos; Exemplar guarda o item físico. Alternativa rejeitada: um agregado Livro com lista de exemplares, porque o empréstimo precisaria bloquear o livro inteiro para mudar um exemplar.

**Estoque calculado a partir dos exemplares.** Contagem por consulta (`COUNT` com filtro de estado), sem coluna de estoque duplicada. Evita divergência entre contador e realidade. Se a consulta ficar lenta, a otimização é um índice, não um contador.

**Validação de CPF e ISBN no domínio.** Os value objects `Cpf` e `Isbn` validam o dígito verificador na construção. A API apenas traduz o erro para HTTP 400.

**Premissa: leitor identificado só por CPF.** O enunciado fala em CPF/CNPJ, mas leitor de biblioteca é pessoa física. CNPJ fica como pendência; se o enunciado oficial exigir, entra como change separada.

**Premissa: ISBN é o identificador de livro.** Tratado como "identificador do tema" para validação. ISBN-13 apenas; ISBN-10 é convertido ou rejeitado, a decidir na implementação.

**Mascaramento de CPF por padrão.** Leitor é dado pessoal; o padrão é mascarar em respostas de consulta, mostrando o CPF completo só no retorno do cadastro.

## Risks / Trade-offs

- [Contagem por consulta pode ficar lenta com muitos exemplares] → Índice em `(livro_id, estado)`; medir antes de otimizar.
- [Mascarar CPF no cadastro e não na consulta pode vazar dado em logs] → Logs não recebem o CPF completo; teste verifica o formato da resposta.
- [Remoção bloqueada por empréstimo ativo depende de outra change] → A regra é checada pela consulta de empréstimos ativos; enquanto `04-emprestimo-devolucao` não existir, a regra fica como teste pendente.
