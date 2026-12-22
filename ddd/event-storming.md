# Event Storming

Quatro fluxos do domínio da biblioteca: cadastros, empréstimo, devolução e reserva. Cada fluxo tem um diagrama Mermaid, com as cores definidas em [README](README.md#convenção-dos-diagramas).

Os comandos são as operações das rotas da API. As regras de cada política vêm dos serviços de aplicação (`backend/src/Application/`) e do domínio (`backend/src/Domain/`), e cada uma tem teste unitário correspondente. Os atores são quem dispara o comando. Os valores padrão (prazo de 14 dias, limite de 3 ativos e prazo de retirada de 3 dias) são premissas documentadas nas changes 04 e 05, e podem ser alterados na configuração.

## 1. Cadastros

Atores: **Administrador**. Todos os comandos de cadastro exigem token JWT.

| Comando | Evento | Origem |
| --- | --- | --- |
| CadastrarLivro | LivroCadastrado | `ServicoCatalogoLivros.CadastrarAsync` |
| CadastrarExemplar | ExemplarCadastrado (nasce disponível) | `ServicoCatalogoLivros.CadastrarExemplarAsync`, construtor de `Exemplar` |
| CadastrarLeitor | LeitorCadastrado | `ServicoCatalogoLeitores.CadastrarAsync` |
| RemoverLivro | LivroRemovido | `ServicoCatalogoLivros.RemoverAsync` |
| RemoverLeitor | LeitorRemovido | `ServicoCatalogoLeitores.RemoverAsync` |

Políticas:

- **ISBN único:** não há dois livros com o mesmo ISBN (`ConflitoCatalogoException`).
- **CPF único:** não há dois leitores com o mesmo CPF (`ConflitoCatalogoException`).
- **Livro com exemplar emprestado não é removido.** A remoção só é aceita se nenhum exemplar estiver com o estado `Emprestado`.
- **Leitor com empréstimo ativo não é removido.** A remoção é recusada enquanto houver empréstimo com estado `Ativo`.

```mermaid
flowchart LR
    adm(["Administrador"]):::ator
    c1["CadastrarLivro"]:::cmd
    p1{{"ISBN único"}}:::pol
    e1["LivroCadastrado"]:::evt
    c2["CadastrarExemplar"]:::cmd
    e2["ExemplarCadastrado"]:::evt
    c3["CadastrarLeitor"]:::cmd
    p3{{"CPF único"}}:::pol
    e3["LeitorCadastrado"]:::evt
    c4["RemoverLivro"]:::cmd
    p4{{"Sem exemplar emprestado"}}:::pol
    e4["LivroRemovido"]:::evt
    c5["RemoverLeitor"]:::cmd
    p5{{"Sem empréstimo ativo"}}:::pol
    e5["LeitorRemovido"]:::evt

    adm --> c1 --> e1
    adm --> c2 --> e2
    adm --> c3 --> e3
    adm --> c4 --> e4
    adm --> c5 --> e5
    p1 -.-> c1
    p3 -.-> c3
    p4 -.-> c4
    p5 -.-> c5

    classDef ator fill:#fff59d,stroke:#f9a825,color:#000
    classDef cmd fill:#8ecbff,stroke:#1565c0,color:#000
    classDef evt fill:#ffb74d,stroke:#e65100,color:#000
    classDef pol fill:#ce93d8,stroke:#6a1b9a,color:#000
```

## 2. Empréstimo

Atores: **Administrador** registra o empréstimo, no balcão. **Leitor** consulta os próprios empréstimos pelo CPF, sem token.

| Comando | Evento | Efeito no estado | Origem |
| --- | --- | --- | --- |
| RegistrarEmprestimo | EmprestimoRegistrado | Exemplar: disponível → emprestado. Empréstimo: nasce `Ativo`, com data prevista = hoje + prazo | `ServicoEmprestimo.RegistrarAsync`, `Exemplar.Emprestar`, `Emprestimo` |

Políticas, avaliadas nesta ordem dentro da transação, com o leitor bloqueado primeiro:

1. **Exemplar disponível.** Um exemplar `Reservado` ou `Emprestado` não pode ser emprestado a outro leitor (`ConflitoCatalogoException`).
2. **Leitor sem atrasado.** Com empréstimo atrasado, o leitor não faz novo empréstimo (`RegraEmprestimoException`, HTTP 422).
3. **Limite de ativos.** O leitor pode ter até 3 empréstimos ativos. O quarto é recusado (`RegraEmprestimoException`).

A consulta pública do leitor (`GET /consulta/emprestimos?cpf=...`) não é um comando. Ela devolve o status calculado na leitura: `ativo`, `atrasado` ou `devolvido`. O status `atrasado` não é um evento gravado.

```mermaid
flowchart LR
    adm(["Administrador"]):::ator
    lei(["Leitor"]):::ator
    c1["RegistrarEmprestimo"]:::cmd
    p1{{"Exemplar disponível"}}:::pol
    p2{{"Leitor sem atrasado"}}:::pol
    p3{{"Até 3 ativos"}}:::pol
    e1["EmprestimoRegistrado"]:::evt
    q1["Consultar por CPF"]:::cmd
    adm --> c1 --> e1
    lei --> q1
    p1 -.-> c1
    p2 -.-> c1
    p3 -.-> c1

    classDef ator fill:#fff59d,stroke:#f9a825,color:#000
    classDef cmd fill:#8ecbff,stroke:#1565c0,color:#000
    classDef evt fill:#ffb74d,stroke:#e65100,color:#000
    classDef pol fill:#ce93d8,stroke:#6a1b9a,color:#000
```

## 3. Devolução

Atores: **Administrador**.

| Comando | Evento | Efeito no estado | Origem |
| --- | --- | --- | --- |
| RegistrarDevolucao | EmprestimoDevolvido | Empréstimo: `Ativo` → `Devolvido`, com data de devolução gravada | `ServicoEmprestimo.DevolverAsync`, `Emprestimo.Devolver` |
| (mesmo comando) | ExemplarDevolvido | Exemplar: `Emprestado` → `Disponivel`, ou → `Reservado` se houver fila | `Exemplar.Devolver` |
| (mesmo comando) | ReservaAtendida | Reserva: `Ativa` → `Atendida`, com prazo de retirada | `GestorFilaReserva.AtenderProximaAsync` |

Políticas:

- **Exemplar precisa estar emprestado.** Devolver um exemplar que não está emprestado é recusado antes de qualquer alteração (`ConflitoCatalogoException`).
- **Devolução aceita após o prazo.** O atraso não impede a devolução, e a multa não é cobrada nesta versão.
- **Atendimento da fila.** Se há reserva ativa para o livro, o exemplar devolvido vai direto para a primeira da fila, sem passar por `Disponivel`. Sem fila, o exemplar volta a `Disponivel`.
- **Reavaliação antes da devolução.** Reservas com prazo vencido são expiradas antes de a devolução ser processada (ver hot spot 1).

```mermaid
flowchart LR
    adm(["Administrador"]):::ator
    c1["RegistrarDevolucao"]:::cmd
    p1{{"Exemplar emprestado"}}:::pol
    p2{{"Atendimento da fila"}}:::pol
    e1["EmprestimoDevolvido"]:::evt
    e2["ExemplarDevolvido"]:::evt
    e3["ReservaAtendida"]:::evt
    adm --> c1 --> e1
    c1 --> e2
    c1 -.-> e3
    p1 -.-> c1
    p2 -.-> e3

    classDef ator fill:#fff59d,stroke:#f9a825,color:#000
    classDef cmd fill:#8ecbff,stroke:#1565c0,color:#000
    classDef evt fill:#ffb74d,stroke:#e65100,color:#000
    classDef pol fill:#ce93d8,stroke:#6a1b9a,color:#000
```

## 4. Reserva

Atores: **Administrador** cria, retira e cancela a reserva em nome do leitor. A API não tem identificação pública do leitor para reservas.

| Comando | Evento | Efeito no estado | Origem |
| --- | --- | --- | --- |
| CriarReserva | ReservaCriada | Reserva nasce `Ativa`, sem exemplar e sem prazo | `ServicoReservas.CriarAsync`, construtor de `Reserva` |
| RetirarReserva | ReservaConcluida e EmprestimoRegistrado | Reserva: `Atendida` → `Concluida`. Exemplar: `Reservado` → `Emprestado`. Novo empréstimo criado | `ServicoEmprestimo.RetirarReservaAsync` |
| CancelarReserva | ReservaCancelada | Reserva: `Ativa` → `Cancelada`. Exemplar não muda | `ServicoReservas.CancelarAsync` |
| (reavaliação) | ReservaExpirada | Reserva: `Atendida` → `Expirada`. Exemplar vai ao próximo da fila ou volta a `Disponivel` | `GestorFilaReserva.ReavaliarAsync` |

Políticas:

- **Sem exemplar disponível.** Com exemplar disponível, o leitor deve fazer empréstimo direto, e a reserva é recusada (`ConflitoCatalogoException`).
- **Uma reserva ativa por leitor e livro.** Não há duas reservas ativas do mesmo leitor para o mesmo livro.
- **Leitor sem atrasado.** Vale para criar e para retirar a reserva.
- **Prazo de retirada.** A reserva atendida tem 3 dias para ser retirada, contados a partir do dia do atendimento. Retirar depois do prazo é recusado.
- **Retirada aplica as regras de empréstimo.** Retirar a reserva é um novo empréstimo: vale o limite de 3 ativos e a regra de atraso.
- **Posição na fila.** Derivada da data de criação e do Id, não gravada. Cancelamentos e expirações não exigem renumeração.

```mermaid
flowchart LR
    lei(["Leitor"]):::ator
    adm(["Administrador"]):::ator
    c1["CriarReserva"]:::cmd
    e1["ReservaCriada"]:::evt
    p1{{"Sem exemplar disponível"}}:::pol
    p2{{"Uma reserva ativa por leitor e livro"}}:::pol
    p3{{"Leitor sem atrasado"}}:::pol
    c2["RetirarReserva"]:::cmd
    p4{{"Prazo de retirada válido"}}:::pol
    e2["ReservaConcluida"]:::evt
    e3["EmprestimoRegistrado"]:::evt
    c3["CancelarReserva"]:::cmd
    e4["ReservaCancelada"]:::evt
    e5["ReservaExpirada"]:::evt
    h1{{"HS1: expiração por reavaliação"}}:::hot
    h2{{"HS2: retirada gera empréstimo"}}:::hot
    h3{{"HS3: quem pode cancelar"}}:::hot

    adm --> c1 --> e1
    lei -. pede via balcão .-> c1
    p1 -.-> c1
    p2 -.-> c1
    p3 -.-> c1
    adm --> c2 --> e2
    c2 --> e3
    p4 -.-> c2
    p3 -.-> c2
    adm --> c3 --> e4
    h3 -.-> c3
    h1 -.-> e5
    h2 -.-> c2

    classDef ator fill:#fff59d,stroke:#f9a825,color:#000
    classDef cmd fill:#8ecbff,stroke:#1565c0,color:#000
    classDef evt fill:#ffb74d,stroke:#e65100,color:#000
    classDef pol fill:#ce93d8,stroke:#6a1b9a,color:#000
    classDef hot fill:#ef9a9a,stroke:#b71c1c,color:#000
```

Nota: a reserva ativa ainda não segura exemplar. O exemplar só fica `Reservado` quando é atendido pela devolução, e um `Disponivel` não é reservado por antecipação.

## Hot spots

Pontos em que o comportamento depende de detalhes que o fluxo não mostra sozinho. Cada um foi verificado contra o código antes de ser descrito.

### HS1. Expiração de reserva por reavaliação, sem gatilho de tempo

**Fato no código.** Não há job nem agendamento. A expiração acontece em `GestorFilaReserva.ReavaliarAsync`, chamada no início destas operações, todas sobre o mesmo livro:

- `ServicoEmprestimo.DevolverAsync`
- `ServicoEmprestimo.RetirarReservaAsync`
- `ServicoReservas.CriarAsync`
- `ServicoReservas.CancelarAsync`
- `ServicoCatalogoLivros.ObterAsync` (`GET /livros/{id}`)

**Consequência.** Uma reserva com prazo vencido continua `Atendida`, e o exemplar continua `Reservado`, até a próxima operação sobre o livro. Nesse intervalo, o exemplar não volta a `Disponivel`.

**Ponto de atenção.** `ServicoReservas.ObterAsync` (`GET /reservas/{id}`) não reavalia a fila. Por isso, essa consulta pode mostrar uma reserva `atendida` com `prazoRetirada` no passado, enquanto nenhuma operação sobre o livro tiver acontecido. A spec da change 05 descreve o comportamento como "na próxima operação do livro", o que é coerente com a implementação. Vale o time decidir se a consulta de reserva deve também reavaliar.

**Decisão.** Registrada como comportamento atual. Não há mudança de código nesta change.

### HS2. Retirada de reserva gera empréstimo e reaplica as regras

**Fato no código.** `ServicoEmprestimo.RetirarReservaAsync` faz, dentro de uma única transação: reavaliação da fila, conclusão da reserva, mudança do exemplar de `Reservado` para `Emprestado` e criação do empréstimo. Antes disso, aplica de novo as regras de atraso e de limite de ativos.

**Consequência.** Se alguma regra falhar (por exemplo, o leitor ficou com um empréstimo atrasado depois de ser atendido), a transação inteira é desfeita: a reserva continua `Atendida`, o exemplar continua `Reservado` e as expirações feitas pela reavaliação no mesmo bloco também são desfeitas. Até o prazo de retirada passar, o exemplar fica bloqueado para os outros leitores da fila.

**Decisão.** Comportamento aceito. A retirada é tratada como um novo empréstimo, e não como uma exceção às regras.

### HS3. Quem pode cancelar reserva

**Fato no código.** A rota `DELETE /reservas/{id}` chama `ServicoReservas.CancelarAsync(id, null, ct)`. Com `leitorId` nulo, o cancelamento é administrativo e não exige dono. O caminho em que só o dono cancela (`leitorId` informado, e outra pessoa recebe 404) existe no serviço, mas nenhuma rota o chama.

**Divergência.** A spec da change 05 (requisito "Cancelamento de reserva") diz que o leitor pode cancelar a própria reserva, com cenário "Cancelamento pelo leitor" e HTTP 200. Hoje não há como o leitor fazer isso: as rotas de reserva são todas administrativas, e a API não identifica o leitor nas reservas. O comportamento implementado é cancelamento só pelo administrador.

**Decisão.** Registrada como divergência em relação à spec da change 05. Não corrigida nesta change, conforme o escopo da documentação.
