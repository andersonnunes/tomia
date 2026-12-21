# Proposal

## Why

O projeto tomia ainda não tem uma página pública de apresentação. A landing page desenhada no Stitch (exportada em `landing.zip`) apresenta a API, a documentação e o fluxo de uso para avaliadores da biblioteca e para desenvolvedores. Publicá-la no GitHub Pages torna o projeto visível sem depender de execução local do back-end.

## What Changes

- Adicionar a landing page estática do tomia ao repositório, na versão clara e na versão escura, em uma única página com alternância de tema.
- Publicar a página pelo GitHub Pages a partir de uma pasta versionada no repositório, sem etapa de build.
- Adaptar os recursos vindos do Stitch para funcionar em subcaminho (`/tomia/`): favicon e links internos relativos.
- Substituir os links de placeholder (`#`, GitHub genérico) pelos destinos reais do projeto e remover âncoras para seções inexistentes.
- Atualizar o `README.md` com o endereço publicado da página e listar o change `00` no planejamento.

## Capabilities

### New Capabilities
- `landing-page`: página pública estática do tomia, publicada no GitHub Pages, com apresentação do projeto, navegação para a documentação da API e alternância de tema claro e escuro.

### Modified Capabilities
- Nenhuma. O projeto ainda não tem specs em `openspec/specs/`.

## Impact

- Novos arquivos estáticos no repositório (HTML, imagens e favicon), em pasta publicada pelo GitHub Pages.
- Dependências externas em tempo de execução: Tailwind via CDN e Google Fonts, carregados pelo navegador.
- Configuração do repositório: ativar GitHub Pages na branch `main`.
- `README.md`: endereço da página e referência ao change `00`.
- Sem impacto no código do back-end nem nos changes `01` a `05`.
