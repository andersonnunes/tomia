# Tasks

## 1. Escopo de documento de identificação

- [x] 1.1 Confirmar no enunciado oficial da Fase 1 que o documento de identificação do leitor é somente CPF (verificação: resposta registrada em design.md, seção Open Questions).
- [x] 1.2 Validar os deltas com `openspec validate 08-escopo-cnpj-relatorio-vulnerabilidades --strict` (verificação: comando sem erros).

## 2. Relatório de análise de vulnerabilidades

- [x] 2.1 Executar `dotnet list backend/Tomia.slnx package --vulnerable --include-transitive` e salvar a saída (verificação: arquivo de saída gerado com a lista de pacotes analisados).
- [x] 2.2 Criar `docs/relatorio-vulnerabilidades.md` com ferramenta, commit analisado, data, tabela de achados (pacote, versão, severidade, tratamento) e seção de aceitação de risco (verificação: arquivo presente e preenchido, com cabeçalho e tabela).
- [x] 2.3 Tratar cada achado como corrigido ou aceito, com justificativa para os aceitos (verificação: nenhum achado da saída de 2.1 sem tratamento no relatório).
- [x] 2.4 Referenciar o relatório no `README.md` (verificação: link presente na seção de documentação do README).
- [x] 2.5 Executar análise SAST com Semgrep (`semgrep scan --config p/csharp backend/src`) e registrar a ferramenta, a versão e o resultado no relatório (verificação: seção SAST presente no relatório com o resultado do scan).
- [x] 2.6 Tratar cada achado SAST como corrigido ou aceito, com justificativa para os aceitos (verificação: nenhum achado do scan de 2.5 sem tratamento no relatório).
- [x] 2.7 Construir a imagem a partir de `backend/Dockerfile` e executar `trivy image` sobre ela, registrando ferramenta, versão, imagem e resultado no relatório (verificação: seção de imagem Docker presente no relatório com o resultado do scan).
- [x] 2.8 Tratar cada achado da imagem como corrigido ou aceito, com justificativa para os aceitos (verificação: nenhum achado do scan de 2.7 sem tratamento no relatório).

## Workflow follow-up

- Arquivar a change após a implementação, com `openspec archive 08-escopo-cnpj-relatorio-vulnerabilidades`.
