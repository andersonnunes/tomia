# Documentação DDD

Modelo de domínio da biblioteca tomia: os fluxos levantados com Event Storming, os agregados e a linguagem ubíqua. Os documentos descrevem o comportamento já implementado nas changes 01 a 05 e foram conferidos contra o código em `backend/src/` e os testes em `backend/tests/`.

## Documentos

- [Event Storming](event-storming.md): os quatro fluxos (cadastros, empréstimo, devolução e reserva), com comandos, eventos, políticas, atores e hot spots.
- [Agregados](agregados.md): diagrama de contexto e um bloco por agregado (Livro, Exemplar, Leitor, Empréstimo e Reserva), com responsabilidade, estados, invariantes e referências por id. Empréstimo e Exemplar são o núcleo do domínio.
- [Linguagem ubíqua](linguagem-ubiqua.md): glossário dos termos do código, com a origem de cada um, os termos a evitar e a decisão de nome para as ambiguidades.

## Convenção dos diagramas

Os diagramas são Mermaid (`flowchart`), renderizados pelo GitHub. Cada cor representa um tipo de elemento do Event Storming:

| Elemento | Cor | Exemplo |
| --- | --- | --- |
| Ator | amarelo | Administrador |
| Comando | azul | RegistrarEmprestimo |
| Evento de domínio | laranja | EmprestimoRegistrado |
| Política | roxo | Leitor sem atrasado |
| Hot spot | vermelho | Expiração por reavaliação |

Os eventos são nomeados no passado e correspondem a uma transição de estado gravada. O código não tem classes de evento de domínio: cada evento é identificado pela operação que o causa e pelo estado que muda.

## Fonte da verdade

O código é a referência. Quando um documento e o código divergem, o documento registra a divergência em vez de corrigir o código, como indicado na seção de revisão de cada arquivo.
