# Agregados

Os cinco agregados do domínio, em `backend/src/Domain/`. Cada bloco traz a responsabilidade, os estados, as invariantes e as referências a outros agregados. As invariantes são as regras que a própria classe ou o serviço de aplicação garante, e cada uma cita o teste que a cobre.

Referências entre agregados são sempre por identificador (`Guid`). Nenhum agregado guarda o objeto de outro. Empréstimo e Exemplar formam o núcleo do domínio, conforme o enunciado: é neles que está a regra de disponibilidade do item físico e o controle de quem está com o livro.

## Contexto

```mermaid
flowchart LR
    Livro["Livro<br/>dados bibliográficos"]
    Exemplar["Exemplar<br/>item físico (núcleo)"]
    Leitor["Leitor<br/>pessoa cadastrada"]
    Emprestimo["Emprestimo<br/>posse de um exemplar (núcleo)"]
    Reserva["Reserva<br/>pedido na fila"]

    Exemplar -- livroId --> Livro
    Reserva -- livroId --> Livro
    Reserva -- leitorId --> Leitor
    Reserva -- exemplarId --> Exemplar
    Emprestimo -- exemplarId --> Exemplar
    Emprestimo -- leitorId --> Leitor

    classDef nucleo fill:#ffe0b2,stroke:#e65100,stroke-width:3px,color:#000
    classDef apoio fill:#e3f2fd,stroke:#1565c0,color:#000
    class Exemplar,Emprestimo nucleo
    class Livro,Leitor,Reserva apoio
```

A regra que liga Empréstimo e Exemplar não mora em nenhum dos dois. A transação do caso de uso (`ServicoEmprestimo.RegistrarAsync` e `DevolverAsync`) altera os dois juntos, com o livro e o leitor bloqueados antes. O Exemplar não sabe que existe um Empréstimo, e o Empréstimo não altera o estado do Exemplar.

## Livro

**Responsabilidade.** Dados bibliográficos: título, autor e ISBN. O item físico é o Exemplar, em outro agregado. O estoque (total e disponíveis) é calculado a partir dos exemplares, não guardado no livro.

**Estados.** Não há máquina de estados.

**Invariantes.**

- Título e autor são obrigatórios, sem espaços nas pontas. Verificado por `Titulo_vazio_e_rejeitado_na_criacao_e_na_atualizacao` e `Autor_vazio_e_rejeitado`.
- O ISBN é válido (ISBN-13 com dígito verificador) e normalizado. Verificado por `Isbn13_valido_e_aceito_e_normalizado` e `Isbn13_com_digito_verificador_errado_e_rejeitado`.
- O ISBN é único entre os livros. Regra do serviço `ServicoCatalogoLivros.CadastrarAsync`, verificada por `Cadastrar_com_isbn_repetido_lanca_conflito_sem_persistir`.
- O ISBN não muda depois do cadastro. Verificado por `Atualizar_altera_titulo_e_autor_sem_alterar_isbn`.
- Um livro com exemplar emprestado não é removido. Verificado por `Remover_livro_com_exemplar_emprestado_lanca_conflito_e_mantem_o_livro`.

**Referências.** Nenhuma para outro agregado. Exemplares e reservas apontam para o livro por `LivroId`.

**Ponto de atenção.** Ver a seção "Remoção em cascata" no fim deste documento.

## Exemplar

**Responsabilidade.** Item físico de um livro. É o dono da regra de disponibilidade: só o próprio Exemplar altera o seu estado, por meio dos métodos de transição.

**Estados.** `Disponivel`, `Emprestado` e `Reservado`. `Reservado` significa que o exemplar foi devolvido e está destinado ao primeiro leitor da fila (ver [linguagem ubíqua](linguagem-ubiqua.md#reservado-e-atendida)).

```mermaid
stateDiagram-v2
    [*] --> Disponivel: cadastro
    Disponivel --> Emprestado: Emprestar (empréstimo direto)
    Emprestado --> Disponivel: Devolver (sem fila)
    Emprestado --> Reservado: Devolver com fila (atendimento)
    Disponivel --> Reservado: Reservar (atendimento)
    Reservado --> Emprestado: EmprestarReservado (retirada)
    Reservado --> Disponivel: LiberarReserva (expiração sem fila)
```

**Invariantes.**

- Um exemplar nasce `Disponivel`. Verificado por `Exemplar_novo_esta_disponivel`.
- Só um exemplar `Disponivel` pode ser emprestado. Verificado por `Emprestar_exemplar_ja_emprestado_e_rejeitado`.
- Só um exemplar `Emprestado` pode ser devolvido. Verificado por `Devolver_exemplar_disponivel_e_rejeitado`.
- Só um exemplar `Disponivel` pode ser reservado. Verificado por `Reservar_exemplar_nao_disponivel_e_rejeitado`.
- Só um exemplar `Reservado` pode ser retirado pelo leitor da reserva ou liberado. Verificado por `Liberar_ou_retirar_exemplar_que_nao_esta_reservado_e_rejeitado`.
- Um exemplar `Reservado` não pode ser emprestado a outro leitor: o empréstimo exige `Disponivel`. Verificado por `Exemplar_reservado_nao_pode_ser_emprestado_a_outro_leitor`.
- O estoque conta como disponível só o exemplar `Disponivel`. Verificado por `Obter_exclui_exemplar_reservado_dos_disponiveis`.

**Referências.** `LivroId`. O exemplar não referencia empréstimo nem reserva.

## Leitor

**Responsabilidade.** Pessoa física cadastrada na biblioteca, identificada pelo CPF. Não guarda empréstimos nem reservas: eles apontam para o leitor por `LeitorId`.

**Estados.** Não há máquina de estados.

**Invariantes.**

- Nome é obrigatório, sem espaços nas pontas. Verificado por `Nome_vazio_e_rejeitado`.
- O CPF é válido (formato, dígitos verificadores e sem dígitos repetidos). Verificado por `Cpf_com_digito_verificador_errado_e_rejeitado` e `Cpf_malformado_ou_com_digitos_repetidos_e_rejeitado`.
- O CPF é único entre os leitores. Verificado por `Cadastrar_com_cpf_repetido_lanca_conflito`.
- O CPF não muda depois do cadastro. Verificado por `Atualizar_nome_nao_altera_cpf`.
- O CPF completo aparece só na resposta do cadastro. Nas demais respostas é mascarado. Verificado por `Cadastrar_retorna_cpf_completo_formatado_apenas_no_cadastro` e `Obter_mostra_cpf_mascarado`.
- Um leitor com empréstimo ativo não é removido. Verificado por `Remover_leitor_com_emprestimo_ativo_lanca_conflito_e_mantem_o_cadastro`.

**Referências.** Nenhuma para outro agregado.

## Emprestimo

**Responsabilidade.** Posse de um exemplar por um leitor, com prazo. Ele é o núcleo do domínio, junto com o Exemplar: é o registro de quem está com cada item e de quando deve devolvê-lo.

**Estados gravados.** `Ativo` e `Devolvido`.

**Status apresentado.** `ativo`, `atrasado` e `devolvido`. O `atrasado` é derivado na leitura, a partir da data prevista e da data atual do servidor, e não é gravado. Não há multa nesta versão.

```mermaid
stateDiagram-v2
    [*] --> Ativo: RegistrarEmprestimo
    Ativo --> Devolvido: Devolver (com ou sem atraso)
    state Ativo {
        [*] --> ativo
        ativo --> atrasado: passa o dia da data prevista
    }
```

**Invariantes.**

- O prazo é positivo. Verificado por `Criar_com_prazo_nao_positivo_lanca_excecao`.
- A data prevista é a data do empréstimo mais o prazo. Verificado por `Criar_define_data_prevista_a_partir_do_prazo_configurado`.
- Só um empréstimo `Ativo` pode ser devolvido, e a devolução não se repete. Verificado por `Devolver_duas_vezes_lanca_regra_de_dominio`.
- A data de devolução é gravada na devolução e fica nula enquanto o empréstimo estiver ativo. Verificado por `Dias_de_emprestimo_sao_nulos_enquanto_ativo_e_a_diferenca_apos_devolucao`.
- Atraso começa só depois do dia do vencimento: no próprio dia previsto, o status é `ativo`. Verificado por `Status_no_dia_do_vencimento_ainda_e_ativo` e `Status_no_dia_seguinte_ao_vencimento_e_atrasado`.
- Empréstimo devolvido nunca aparece como atrasado. Verificado por `Emprestimo_devolvido_nao_fica_atrasado_mesmo_com_data_passada`.
- Devolução após o prazo fecha o registro sem multa. Verificado por `Devolucao_de_empréstimo_atrasado_fecha_o_registro_sem_multa`.
- Um leitor com empréstimo atrasado não faz novo empréstimo. Regra do serviço `ServicoEmprestimo.RegistrarAsync` e da retirada de reserva, verificada por `Registrar_para_leitor_com_emprestimo_atrasado_lanca_regra_e_nao_cria_emprestimo`.
- Um leitor tem no máximo 3 empréstimos ativos (valor padrão, configurável). O quarto é recusado. Verificado por `Limite_aceita_ate_o_terceiro_emprestimo_e_rejeita_o_quarto` e `Quarto_emprestimo_ativo_do_leitor_e_rejeitado_com_regra`.

**Referências.** `ExemplarId` e `LeitorId`.

## Reserva

**Responsabilidade.** Pedido de um leitor por um livro que não tem exemplar disponível. Ela entra na fila e, quando um exemplar é devolvido, recebe o exemplar e um prazo para retirada.

**Estados.** `Ativa`, `Atendida`, `Concluida`, `Cancelada` e `Expirada`. Os três últimos são finais.

```mermaid
stateDiagram-v2
    [*] --> Ativa: CriarReserva
    Ativa --> Atendida: Atender (devolução com fila)
    Ativa --> Cancelada: Cancelar
    Atendida --> Concluida: Concluir (retirada no prazo)
    Atendida --> Expirada: Expirar (prazo vencido)
```

**Invariantes.**

- Uma reserva nasce `Ativa`, sem exemplar e sem prazo. Verificado por `Nova_reserva_nasce_ativa_sem_exemplar_nem_prazo`.
- Só uma reserva `Ativa` pode ser atendida, e o atendimento grava o exemplar e o prazo de retirada. Verificado por `Ativa_pode_ser_atendida_com_exemplar_e_prazo`.
- O prazo de retirada é o dia do atendimento mais 3 dias (valor padrão). Verificado por `Politica_padrao_usa_tres_dias_de_retirada`.
- Só uma reserva `Atendida` dentro do prazo pode ser concluída. Verificado por `Atendida_so_pode_ser_concluida_dentro_do_prazo` e `Conclusao_apos_o_prazo_e_rejeitada`.
- Só uma reserva `Ativa` pode ser cancelada. Uma reserva `Atendida` não é cancelável nesta versão. Verificado por `Ativa_pode_ser_cancelada_e_nao_volta_a_ser_atendida` e `Atendida_nao_pode_ser_cancelada`.
- Só uma reserva `Atendida` com prazo vencido pode expirar. Verificado por `Atendida_com_prazo_vencido_expira` e `Expirar_com_prazo_ainda_valido_e_rejeitado`.
- Um leitor tem no máximo uma reserva ativa por livro. Verificado por `Criar_reserva_duplicada_do_mesmo_leitor_rejeita_sem_criar_outra`.
- A reserva só é criada se não há exemplar disponível. Verificado por `Criar_reserva_com_exemplar_disponivel_rejeita_e_orienta_emprestimo_direto`.
- A posição na fila é derivada da data de criação e do Id, e só reservas `Ativa` ocupam posição. Verificado por `Fila_considera_so_reservas_ativas_em_ordem_de_criacao`, `Posicao_na_fila_nao_muda_quando_item_intermediario_e_cancelado` e `Posicao_de_reserva_nao_ativa_e_nula`.
- Retirada fora do prazo é recusada. Verificado por `Retirada_apos_o_prazo_e_rejeitada`.

**Referências.** `LivroId`, `LeitorId` e, depois do atendimento, `ExemplarId`.

## Remoção em cascata

Ponto de atenção, não é uma invariante. As chaves estrangeiras do banco estão configuradas assim (`backend/src/Infrastructure/Persistence/Configuracoes/`):

- Exemplar → Livro: `Cascade`. Remover o livro remove os exemplares.
- Reserva → Livro e Reserva → Leitor: `Cascade`. Remover o livro ou o leitor remove as reservas, inclusive as ativas.
- Reserva → Exemplar: `SetNull`.
- Emprestimo → Exemplar e Emprestimo → Leitor: `Cascade`. Remover o livro ou o leitor remove também os empréstimos devolvidos, que são o histórico.

A regra de remoção só bloqueia o caso de exemplar emprestado (livro) e de empréstimo ativo (leitor). Reservas ativas não bloqueiam a remoção de livro, e a remoção as apaga em silêncio. Os testes unitários usam repositórios em memória e não cobrem esse comportamento de banco.
