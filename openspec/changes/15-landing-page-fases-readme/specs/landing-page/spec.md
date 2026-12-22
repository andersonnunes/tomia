# Spec Delta

## ADDED Requirements

### Requirement: Evolução do projeto por fase
A landing page SHALL apresentar uma seção de evolução do projeto dividida em Fase 1 e Fase 2, listando o que foi entregue em cada fase e o status de cada fase, sem marcar como entregue item que ainda não foi concluído.

#### Scenario: Fase 1 entregue
- **WHEN** o visitante abre a seção de evolução do projeto
- **THEN** a Fase 1 aparece com status concluído e lista as funcionalidades da Fase 1

#### Scenario: Fase 2 em andamento
- **WHEN** o visitante abre a seção de evolução do projeto
- **THEN** a Fase 2 aparece com status em andamento e lista seus itens com o status de cada um

#### Scenario: Seção acessível pelo menu
- **WHEN** o visitante clica no item de evolução do menu de navegação
- **THEN** a página rola até a seção de evolução do projeto
