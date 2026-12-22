# Tasks

## 1. Estrutura

- [x] 1.1 Criar a pasta `ddd/` na raiz com `README.md` que indexa os três documentos e explica a convenção dos diagramas (cores por tipo de elemento do Event Storming). Verificar que o GitHub renderiza o índice e que os links internos funcionam.

## 2. Event Storming

- [x] 2.1 Escrever `ddd/event-storming.md` com os quatro fluxos (cadastros, empréstimo, devolução e reserva), um diagrama Mermaid por fluxo, listando comandos, eventos de domínio, políticas com suas regras (leitor sem atrasado, limite de ativos, exemplar disponível, fila) e atores. Verificar que cada evento listado existe no código ou na spec da change correspondente.
- [x] 2.2 Registrar os hot spots em `ddd/event-storming.md`: expiração de reserva por reavaliação no início de operações sobre o livro (sem gatilho de tempo), retirada de reserva que gera empréstimo, e quem pode cancelar reserva. Verificar cada hot spot contra `GestorFilaReserva.cs` e `ServicoEmprestimo.RetirarReservaAsync` antes de afirmar o comportamento.

## 3. Agregados e contexto

- [x] 3.1 Escrever `ddd/agregados.md` com um diagrama Mermaid de contexto e um bloco por agregado (Livro, Exemplar, Leitor, Emprestimo, Reserva): responsabilidade, estados, invariantes e referências por id. Destacar Emprestimo e Exemplar como núcleo, conforme o enunciado. Verificar cada invariante contra os testes em `backend/tests/Tomia.UnitTests/`.

## 4. Linguagem ubíqua

- [x] 4.1 Escrever `ddd/linguagem-ubiqua.md` com o glossário: termo, definição, classe ou enum de origem e, quando houver, termos a evitar. Incluir Livro, Exemplar, Leitor, Empréstimo, Devolução, Reserva, Fila, Atendida, Retirada, Prazo de retirada, Atrasado (derivado, não gravado), Expirada, Reservado e Disponível.
- [x] 4.2 Na mesma página, registrar a decisão de nome para as ambiguidades: "Reservado" (exemplar) x "Atendida" (reserva), e "Ativo" como estado gravado x status apresentado. Verificar que cada decisão cita o enum de origem e não renomeia nada no código.

## 5. README e revisão

- [x] 5.1 Adicionar seção "Documentação DDD" no `README.md` com link para `ddd/README.md`, sem alterar as outras seções.
- [x] 5.2 Revisar os quatro arquivos contra o código: cada termo do glossário, evento e invariante aparece no código ou na spec. Registrar no próprio arquivo qualquer divergência encontrada em vez de corrigir o código.
