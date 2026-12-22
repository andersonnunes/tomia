# Linguagem ubíqua

Glossário dos termos do domínio. Cada termo cita a classe ou o enum de origem em `backend/src/`. O nome em português é o adotado na documentação e nas specs. Quando o código usa identificadores sem acento (por exemplo, `Disponivel`), o termo em português mantém o acento, e o identificador é citado como está no código.

Os nomes foram conferidos contra o código, e nenhum deles foi renomeado no código nesta change. Quando um termo a evitar aparece no código, a divergência está registrada abaixo.

## Termos

| Termo | Definição | Origem no código | Termos a evitar |
| --- | --- | --- | --- |
| Livro | Dados bibliográficos de uma obra: título, autor e ISBN. Não representa um item físico. | `Domain/Catalogo/Livro` | Título usado no lugar do livro |
| Exemplar | Item físico de um livro. É o que é emprestado, e tem um estado de disponibilidade próprio. | `Domain/Catalogo/Exemplar`, `EstadoExemplar` | Cópia, item (sem qualificar), unidade |
| Leitor | Pessoa física cadastrada, identificada pelo CPF. | `Domain/Catalogo/Leitor` | Usuário, aluno, cliente. Usuário é o administrador autenticado (ver nota abaixo). |
| Empréstimo | Posse de um exemplar por um leitor, com data de empréstimo e data prevista de devolução. | `Domain/Emprestimos/Emprestimo`, `EstadoEmprestimo` | Aluguel, reserva (uma reserva não é um empréstimo) |
| Devolução | Ato de receber o exemplar de volta. Fecha o empréstimo e libera o exemplar, ou o passa ao próximo da fila. | `ServicoEmprestimo.DevolverAsync`, `Emprestimo.Devolver` | Retorno, entrega |
| Reserva | Pedido de um leitor por um livro sem exemplar disponível. Entra na fila e recebe um exemplar quando há devolução. | `Domain/Reservas/Reserva`, `EstadoReserva` | Empréstimo antecipado, agendamento |
| Fila | Reservas ativas de um livro, em ordem de criação. A posição é derivada, não gravada. | `Domain/Reservas/FilaReserva` | Lista de espera |
| Atendida | Estado da reserva quando um exemplar foi reservado para ela e há prazo para retirada. | `EstadoReserva.Atendida` | Reservada (ver [Reservado e Atendida](#reservado-e-atendida)) |
| Retirada | Ato de o leitor pegar o exemplar que lhe foi reservado. Gera um empréstimo e conclui a reserva. | `ServicoEmprestimo.RetirarReservaAsync`, `Reserva.Concluir` | Empréstimo (a retirada gera um empréstimo, mas a operação é a retirada) |
| Prazo de retirada | Último dia em que o leitor pode retirar o exemplar reservado. Padrão de 3 dias, a partir do atendimento. | `Reserva.PrazoRetirada`, `PoliticaReserva.PrazoRetiradaDias` | Validade, vencimento da reserva |
| Atrasado | Status de um empréstimo ativo cuja data prevista é anterior ao dia de hoje. É derivado na leitura, não gravado. | `StatusEmprestimo.Atrasado`, `Emprestimo.EstaAtrasadoEm` | Vencido (o empréstimo vence no dia previsto e fica atrasado no dia seguinte) |
| Expirada | Estado final da reserva atendida cujo prazo de retirada venceu sem retirada. | `EstadoReserva.Expirada`, `Reserva.Expirar` | Cancelada (a cancelada é outra situação, feita pelo administrador antes do atendimento) |
| Reservado | Estado do exemplar devolvido que está destinado ao primeiro da fila. Não pode ser emprestado a outro leitor. | `EstadoExemplar.Reservado` | Atendida (ver [Reservado e Atendida](#reservado-e-atendida)) |
| Disponível | Estado do exemplar que pode ser emprestado ou reservado. | `EstadoExemplar.Disponivel`; na API, o rótulo é `disponivel` | Livre, em estoque |

Os rótulos da API seguem a mesma linguagem em minúsculas e sem acento, por exemplo `disponivel`, `reservado`, `atendida`, `expirada`, `atrasado`. Os rótulos são a forma que o consumidor da API vê, e não mudam o nome do conceito.

**Nota sobre "usuário".** O módulo de autenticação usa "usuário" para as credenciais do administrador (`ServicoAutenticacao.Autenticar`). No domínio da biblioteca, "usuário" não deve designar o leitor, para não confundir quem opera o sistema com quem frequenta a biblioteca.

## Reservado e Atendida

**Problema.** Os dois nomes descrevem o mesmo momento do fluxo de devolução com fila: o exemplar foi devolvido e está destinado a alguém. Em um caso, o nome está no exemplar (`EstadoExemplar.Reservado`). No outro, está na reserva (`EstadoReserva.Atendida`). Sem uma regra, "reservado" poderia ser usado para a reserva, e "atendida" para o exemplar.

**Decisão.** Os dois nomes são mantidos, cada um no seu agregado:

- **Reservado** é o estado do **exemplar**. Diz que ele está fora do estoque de empréstimo, destinado a um leitor da fila.
- **Atendida** é o estado da **reserva**. Diz que ela recebeu um exemplar e tem prazo de retirada.
- Quando um exemplar está `Reservado`, a reserva que o segura está `Atendida`. Os dois estados sempre andam juntos na transição: `ReservaAtendida` e `ExemplarDevolvido` ocorrem na mesma operação.
- Não se diz "reserva reservada" nem "exemplar atendido".

**Verificação.** O comentário de `Exemplar.cs` define `Reservado` como "devolvido e destinado ao primeiro leitor da fila", e o comentário de `Reserva.cs` define `Atendida` como "exemplar reservado e prazo de retirada". Nenhum dos dois nomes foi alterado no código.

## Ativo: estado gravado x status apresentado

**Problema.** Há dois enums com o valor `Ativo`:

- `EstadoEmprestimo.Ativo`: estado **gravado** no banco. Significa "ainda não devolvido", e inclui os empréstimos atrasados.
- `StatusEmprestimo.Ativo`: status **apresentado** ao consumidor. Significa "ainda não devolvido e não atrasado". Na API, o rótulo é `ativo`.

**Decisão.**

- Em regras de domínio, "empréstimo ativo" significa o estado gravado `EstadoEmprestimo.Ativo`. Essa é a base do limite de ativos (`ContarAtivosDoLeitorAsync`) e da remoção de leitor (`ExisteAtivoDoLeitorAsync`). Um leitor com empréstimo atrasado conta como tendo empréstimo ativo.
- Na resposta da API, "status" significa o valor de `StatusEmprestimo`: `ativo`, `atrasado` ou `devolvido`. Um empréstimo atrasado aparece com status `atrasado`, e não `ativo`.
- Na documentação, "ativo" sem qualificação quer dizer estado gravado. Quando se fala do que a API mostra, usa-se "status".

**Verificação.** `RepositorioEmprestimos.ContarAtivosDoLeitorAsync` filtra por `EstadoEmprestimo.Ativo`. `Emprestimo.StatusEm` calcula `StatusEmprestimo.Atrasado` sem gravar nada.

## Divergências

Nenhuma divergência de nome foi encontrada entre os termos deste glossário e o código. A divergência de comportamento sobre o cancelamento de reserva pelo leitor está em [Event Storming, HS3](event-storming.md#hs3-quem-pode-cancelar-reserva).
