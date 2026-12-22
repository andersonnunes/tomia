# analise-seguranca-codigo Specification

## Purpose

Garante que o back-end tenha uma análise de vulnerabilidades do código-fonte registrada no repositório, com ferramenta identificada, escopo analisado e tratamento de cada achado.

## Requirements

### Requirement: Relatório de análise de vulnerabilidades versionado
O repositório SHALL conter um relatório de análise de vulnerabilidades do código-fonte do back-end, versionado junto ao código. O relatório SHALL identificar a ferramenta utilizada, a versão do código analisada e a data da análise.

#### Scenario: Relatório presente no repositório
- **WHEN** o repositório é consultado após a implementação desta change
- **THEN** existe um arquivo de relatório de análise de vulnerabilidades com a ferramenta, a versão analisada e a data da análise

### Requirement: Achados classificados e tratados
O relatório SHALL listar cada achado com sua severidade e SHALL informar, para cada um, se foi corrigido ou aceito como risco, com a justificativa.

#### Scenario: Achado corrigido
- **WHEN** a análise identifica uma vulnerabilidade que foi corrigida
- **THEN** o relatório registra o achado, sua severidade e a indicação de correção

#### Scenario: Achado aceito como risco
- **WHEN** a análise identifica uma vulnerabilidade que não será corrigida
- **THEN** o relatório registra o achado, sua severidade e a justificativa da aceitação do risco
