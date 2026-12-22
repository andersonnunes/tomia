# Design

## Context

O repositório publica `docs/` no GitHub Pages pela change `00-landing-page-github-pages`, então qualquer arquivo dentro de `docs/` vira URL pública e Markdown ali é servido como texto puro, sem renderização. Os diagramas precisam ser lidos no próprio GitHub. Os agregados estão em `backend/src/Domain/` (Livro, Exemplar, Leitor, Emprestimo, Reserva) e as regras de fila e expiração em `backend/src/Application/Reservas/GestorFilaReserva.cs`. Ver `proposal.md`, seção "Why".

## Goals / Non-Goals

**Goals:**
- Documentação DDD legível diretamente no GitHub, sem build.
- Diagramas versionados junto do texto, revisáveis em PR.
- Um glossário único, referenciado pelas specs futuras.

**Non-Goals:**
- Não criar o quadro Miro nesta change (ver Decisions, item 3).
- Não alterar código, specs existentes nem `docs/`.
- Não documentar o módulo de autenticação em detalhe: ele não tem fluxo de domínio.

## Decisions

**1. Local: `ddd/` na raiz, fora de `docs/`.** `docs/` é a origem do GitHub Pages; Markdown ali seria publicado como arquivo bruto na página pública. A pasta `ddd/` na raiz é lida pelo GitHub como repositório comum. Alternativa descartada: `docs/ddd/`, por conflitar com a publicação.

**2. Diagramas em Mermaid dentro dos `.md`.** O GitHub renderiza Mermaid nativamente, então não há imagem para manter nem ferramenta externa. Os diagramas de Event Storming usam `flowchart` com convenção de cores por tipo (comando, evento, política, hot spot). Alternativa descartada: ASCII, por ser menos legível em PR e sem estilo.

**3. Miro fica de fora desta change.** O Miro não é versionável e exige conta e permissão; o enunciado aceita "Miro ou equivalente". O Markdown é a fonte. Se o time quiser um quadro, ele é criado depois a partir de `ddd/event-storming.md`, sem mudar os arquivos.

**4. Três arquivos, um por assunto.** `ddd/event-storming.md` (fluxos, comandos, eventos, políticas, hot spots), `ddd/agregados.md` (agregados, fronteiras e referências por id, com diagrama de contexto) e `ddd/linguagem-ubiqua.md` (glossário e decisões de nomenclatura). Um `ddd/README.md` indexa os três. Alternativa descartada: arquivo único, longo demais para revisão.

**5. Glossário é a referência de nomes.** Termos do código (`EstadoReserva.Atendida`, `EstadoExemplar.Reservado`) são registrados com o nome adotado. Quando o código usa dois nomes para o mesmo conceito, o glossário escolhe um e lista o outro em "evitar". A escolha é registrada na documentação, sem renomear nada no código nesta change.

## Risks / Trade-offs

- **[Documentação desatualizar em relação ao código]** → Cada termo do glossário cita a classe ou enum de origem, para facilitar a revisão quando o código mudar.
- **[Diagrama grande demais para renderizar no GitHub]** → Um diagrama por fluxo, em vez de um único diagrama com os quatro fluxos.
- **[Avaliador exigir o quadro Miro]** → A decisão 3 fica registrada; se for exigido, o quadro é criado a partir dos arquivos de `ddd/`.

## Migration Plan

Não há migração. A change adiciona arquivos e uma seção no `README.md`. Reversão: remover `ddd/` e a seção do `README.md`.
