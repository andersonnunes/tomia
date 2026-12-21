# Tasks

## 1. Preparação dos arquivos

- [x] 1.1 Criar `docs/` e `docs/assets/`, copiar `assets/tomia-logo.svg` para `docs/assets/tomia-logo.svg` e verificar com `diff` que os dois arquivos são idênticos
- [x] 1.2 Extrair `tomia_landing_page/code.html` e `tomia_landing_page_dark/code.html` do zip para um diretório temporário vazio fora do repositório, sem executar nada, e verificar com `grep -c '<script'` quais scripts existem antes de copiar qualquer trecho

## 2. Página única com os dois temas

- [x] 2.1 Criar `docs/index.html` a partir da versão clara, incorporando as classes `dark:` e o botão `data-theme-toggle` do Stitch, e verificar que a página abre localmente com `python3 -m http.server` em `docs/` sem erros no console
- [x] 2.2 Trocar o favicon `../../images/tomia-favicon.svg` e a logo para `assets/tomia-logo.svg` e verificar com `grep -c '\.\./' docs/index.html` que o resultado é `0` — Nota: a logo do cabeçalho e do rodapé permanece como SVG inline do Stitch (cor via currentColor, adapta ao tema escuro); o `assets/tomia-logo.svg` é usado só como favicon. Desvio aceito pelo autor.
- [x] 2.3 Substituir os links `href="#"`, `https://github.com` genérico e `#swagger`/`#openspec`/`#readme` pelos destinos definidos em design.md (decisão 6) e verificar com `grep -n 'href="#"' docs/index.html` que não há saídas

## 3. Tema claro e escuro

- [x] 3.1 Adicionar script inline no `<head>` que aplica a classe `dark` antes da pintura, lendo `localStorage` (`tomia-tema`) ou `prefers-color-scheme`, e verificar que não há piscada ao recarregar com tema escuro salvo
- [x] 3.2 Ligar o botão `data-theme-toggle` para alternar a classe `dark` e gravar `tomia-tema` e verificar que a troca acontece sem recarregar a página e persiste após recarregar

## 4. Acessibilidade

- [x] 4.1 Adicionar regra `@media (prefers-reduced-motion: reduce)` que desativa as transições e animações de revelação e de pulso dos circuitos e verificar com DevTools (emulação de movimento reduzido) que nenhuma animação roda
- [x] 4.2 Garantir fallback de fonte serif e sans-serif no CSS e verificar com `grep -n 'font-family\|Gelasio' docs/index.html` que os fallbacks estão declarados

## 5. Publicação e documentação

- [x] 5.1 Ativar GitHub Pages em Settings > Pages com branch `main` e pasta `/docs`, e verificar que o GitHub mostra o endereço publicado
- [x] 5.2 Atualizar `README.md` com o endereço `https://andersonnunes.github.io/tomia/` e com a lista do change `00-landing-page-github-pages`, e verificar com `grep -n 'andersonnunes.github.io' README.md` que a linha existe

## 6. Verificação de integração

- [x] 6.1 Abrir `https://andersonnunes.github.io/tomia/` e verificar status 200 na página e em `assets/tomia-logo.svg`, sem erro 404 no console do navegador
- [x] 6.2 Verificar a página publicada nos dois temas e em largura de celular (menu recolhido em hambúrguer, hero empilhado), conforme a spec `landing-page`

## Workflow follow-up

- Arquivar o change `00-landing-page-github-pages` depois que a verificação de integração passar.
