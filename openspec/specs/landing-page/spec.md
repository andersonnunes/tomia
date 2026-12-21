# landing-page Specification

## Purpose
Página pública e estática do tomia, publicada no GitHub Pages, que apresenta o projeto da biblioteca pública e direciona leitores e desenvolvedores para a documentação da API.

## Requirements
### Requirement: Página publicada no GitHub Pages
A landing page SHALL ser servida pelo GitHub Pages a partir de arquivos estáticos versionados no repositório, sem etapa de build, e SHALL ser acessível pelo endereço `/tomia/` do domínio do GitHub Pages.

#### Scenario: Acesso à página publicada
- **WHEN** um visitante abre o endereço publicado do tomia
- **THEN** a página inicial é exibida com status HTTP 200

#### Scenario: Recursos em subcaminho
- **WHEN** a página é carregada a partir de `/tomia/`
- **THEN** o favicon, a logo e os links internos são resolvidos sem erro 404

### Requirement: Apresentação do projeto
A landing page SHALL apresentar o tomia como back-end da biblioteca pública e SHALL conter seções de API, de como funciona e de administração, em português do Brasil.

#### Scenario: Conteúdo principal visível
- **WHEN** a página é aberta em um desktop
- **THEN** o título do projeto e a descrição do back-end da biblioteca pública são visíveis acima da dobra

### Requirement: Navegação sem links de placeholder
Todo link da landing page SHALL apontar para um destino real do projeto ou para uma seção existente da própria página, e nenhum link SHALL usar `#` como destino vazio.

#### Scenario: Âncora interna existente
- **WHEN** o visitante clica em um link com âncora interna
- **THEN** a página rola até a seção correspondente existente

#### Scenario: Link externo do repositório
- **WHEN** o visitante clica no link de código-fonte
- **THEN** o navegador abre o repositório do tomia em nova aba

### Requirement: Alternância de tema claro e escuro
A landing page SHALL oferecer tema claro e tema escuro, SHALL usar o tema do sistema operacional como padrão e SHALL permitir ao visitante trocar o tema manualmente.

#### Scenario: Tema padrão do sistema
- **WHEN** o sistema operacional do visitante está em modo escuro e nenhuma escolha foi salva
- **THEN** a página é exibida no tema escuro

#### Scenario: Troca manual de tema
- **WHEN** o visitante aciona o controle de tema
- **THEN** a página alterna entre claro e escuro sem recarregar

### Requirement: Acessibilidade mínima
A landing page SHALL manter contraste de texto conforme o design system do tomia e SHALL respeitar `prefers-reduced-motion` nas animações.

#### Scenario: Movimento reduzido
- **WHEN** o visitante tem a preferência de movimento reduzido ativada
- **THEN** as animações de revelação e de pulso dos circuitos não são executadas
