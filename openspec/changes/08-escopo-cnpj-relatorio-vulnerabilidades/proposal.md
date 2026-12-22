# Proposal

## Why

O enunciado da Fase 1 (tema Biblioteca pública) pede validação de CPF/CNPJ e um relatório de análise de vulnerabilidades do código. A verificação no repositório mostrou que:

- a validação de documento já existe apenas para CPF, e o CNPJ não se aplica ao público da biblioteca (leitores são pessoas físicas). Isso precisa ficar registrado como decisão de escopo, para que a lacuna não seja reaberta;
- não existe relatório de scan de vulnerabilidades, nem ferramenta de análise citada no projeto, nem pipeline de CI que o gere.

## What Changes

- Registrar que CNPJ está fora do escopo do cadastro de leitores: o sistema valida somente CPF e não há requisito de CNPJ.
- Definir o requisito do relatório de análise de vulnerabilidades do código, com ferramenta de scan, escopo analisado, achados e tratamento de cada achado.
- Nenhuma alteração de código nesta change. A geração do relatório e a execução do scan ficam para a fase de implementação.

## Capabilities

### New Capabilities
- `analise-seguranca-codigo`: análise de vulnerabilidades do código-fonte do back-end, com relatório versionado no repositório.

### Modified Capabilities
- `cadastro-leitores`: acrescenta o escopo explícito de documento de identificação (somente CPF; CNPJ fora do escopo).

## Impact

- Specs: novo `openspec/specs/analise-seguranca-codigo/` (após arquivamento) e delta em `cadastro-leitores`.
- Documentação: relatório de vulnerabilidades no repositório, a ser criado na implementação.
- Código: nenhum nesta change.
