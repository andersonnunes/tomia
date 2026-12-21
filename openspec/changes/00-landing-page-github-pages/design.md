# Design

## Context

O repositório `andersonnunes/tomia` é um projeto de back-end sem nenhum arquivo servido pela web. A logo fica em `assets/tomia-logo.svg`, e o zip do Stitch traz duas versões quase idênticas da página, ambas com `darkMode: 'class'` e um botão `data-theme-toggle` já pronto. O GitHub Pages serve apenas o conteúdo de uma pasta (`/docs` ou `/`) da branch publicada, então os arquivos da landing precisam estar dentro dela. O endereço resultante é `https://andersonnunes.github.io/tomia/`. Ver `proposal.md`, seção "Why".

## Goals / Non-Goals

**Goals:**
- Publicar uma única página estática com tema claro e escuro, a partir de `docs/` na branch `main`.
- Manter a estrutura de arquivos do Stitch para facilitar futuras reexportações.
- Tornar a logo e o favicon independentes da raiz do domínio.

**Non-Goals:**
- Não criar workflow de GitHub Actions nem etapa de build (ver Decisions).
- Não alterar o back-end, o `openspec/specs/` nem os changes `01` a `05`.
- Não criar páginas adicionais (documentação, blog, política de privacidade).

## Decisions

**1. Publicação por "Deploy from branch" com a pasta `docs/`.** Settings > Pages apontando para `main` e `/docs`. Alternativa considerada: workflow do GitHub Actions publicando uma pasta `site/`. Descartada agora porque a página é estática e um workflow adicionaria um arquivo de CI para manter sem ganho. Pode ser trocada depois sem mudar os arquivos da página.

**2. Uma página com os dois temas.** Usar a versão clara como base e manter as classes `dark:` do Stitch. O tema é controlado por `class="dark"` na tag `<html>`. Alternativa: duas páginas (`index.html` e `dark/index.html`). Descartada porque duplicaria o conteúdo e o botão de alternância já existe no Stitch.

**3. Tema inicial sem flash.** Um pequeno script inline no `<head>` lê a preferência salva em `localStorage` (chave `tomia-tema`) ou, na falta dela, `prefers-color-scheme`, e aplica a classe antes da primeira pintura. O botão `data-theme-toggle` grava a escolha. Esse é o único JavaScript da página.

**4. Tailwind e fontes via CDN, sem build.** Mantém o HTML idêntico ao exportado do Stitch. Risco: o Tailwind Play CDN não é recomendado para produção (ver Risks).

**5. Assets locais em `docs/assets/`.** Copiar `assets/tomia-logo.svg` para `docs/assets/tomia-logo.svg` e usá-lo como favicon e logo. Caminhos relativos (`assets/...`, sem `/` inicial) garantem que funcionem em `/tomia/`. Não se usa o `../../images/tomia-favicon.svg` do Stitch, porque esse arquivo não existe no repositório.

**6. Destinos dos links.** O back-end não está publicado, então os links de API e de documentação apontam para seções da própria página ou para o `README.md` no GitHub (`https://github.com/andersonnunes/tomia#readme`). "Entrar" (administração) aponta para a seção `#admin`, que descreve o acesso de administradores. O link de código-fonte aponta para `https://github.com/andersonnunes/tomia`. Nenhum link fica com `href="#"`.

## Risks / Trade-offs

- **Tailwind Play CDN em produção** → A página depende de um script externo e de uma compilação em tempo de execução. Mitigação: é uma página estática pequena; se houver problema, a troca para um CSS compilado é localizada e não muda o conteúdo.
- **Dependência de terceiros (Google Fonts, cdn.tailwindcss.com)** → Sem internet, a página abre sem as fontes e sem estilo. Mitigação: fallback de fonte serif e sans-serif no CSS.
- **Duplicação da logo** (`assets/` e `docs/assets/`) → Mitigação: o `README.md` continua usando `assets/tomia-logo.svg`; a cópia em `docs/` é a única usada pela página. Se a logo mudar, as duas cópias precisam ser atualizadas.
- **Links de API apontando para o README** → Não há documentação Swagger publicada. Mitigação: trocar o destino quando o back-end tiver uma URL pública.

## Migration Plan

1. Criar `docs/index.html` e `docs/assets/tomia-logo.svg`.
2. Ativar GitHub Pages em Settings > Pages: branch `main`, pasta `/docs`.
3. Verificar o endereço `https://andersonnunes.github.io/tomia/` e os recursos sem 404.
4. Atualizar o `README.md` com o endereço publicado.

Rollback: desativar o GitHub Pages ou remover `docs/`. Nenhum dado é afetado.

## Open Questions

- Nenhuma no momento. Se a branch de publicação precisar ser outra além de `main`, isso muda só a configuração do Pages.
