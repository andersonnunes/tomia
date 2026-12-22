# Relatório de análise de vulnerabilidades

Relatório da análise de vulnerabilidades do back-end (`backend/`), produzido pela change `08-escopo-cnpj-relatorio-vulnerabilidades`. A análise tem três partes: SAST sobre o código-fonte, análise de dependências NuGet e scan da imagem Docker.

| Campo | Valor |
|---|---|
| Commit analisado | `25abbdd` |
| Data da análise | 2026-12-22 |

## Ferramentas

| Análise | Ferramenta | Versão | Alvo | Fontes |
|---|---|---|---|---|
| SAST | Semgrep, conjunto de regras `p/csharp` | 1.190.0 | `backend/src` (71 arquivos) | Registro de regras do Semgrep |
| Dependências | `dotnet list package --vulnerable --include-transitive` | SDK .NET 11.0.101 | Solução `backend/Tomia.slnx` | `https://api.nuget.org/v3/index.json` e `https://gitlab.com/api/v4/groups/61482643/-/packages/nuget/index.json` |
| Imagem Docker | Trivy (`trivy image --scanners vuln`) | 0.72.0 | `tomia-api:scan-08`, construída de `backend/Dockerfile` (base `mcr.microsoft.com/dotnet/aspnet:11.0`, Ubuntu 26.04) | Banco de vulnerabilidades do Trivy |

## Escopo e limites

- **SAST:** analisa o código de produção em `backend/src`. O Semgrep ignora por padrão os arquivos de teste em `backend/tests`, então os testes não entram nesta análise. O conjunto `p/csharp` vem de um registro remoto, então o resultado pode mudar se as regras forem atualizadas.
- **Dependências:** analisa os pacotes NuGet diretos e transitivos dos seis projetos do back-end.
- **Imagem Docker:** analisa os pacotes do sistema operacional da imagem base e os artefatos .NET publicados. A imagem foi construída nesta data a partir do código do commit analisado. O Trivy consulta o banco de vulnerabilidades no momento da execução.

## Achados SAST

Um achado, classificado como falso positivo.

| Regra | Arquivo | Linha | Severidade (Semgrep) | Tratamento |
|---|---|---|---|---|
| `csharp.lang.security.sqli.csharp-sqli` (CWE-89) | `backend/src/Infrastructure/Persistence/MigracaoCpfCriptografado.cs` | 122 | ERROR | Falso positivo, aceito (ver justificativa) |

**Justificativa do falso positivo.** O achado está no helper `Comando`, que recebe o texto SQL como parâmetro e o atribui a `CommandText`. O Semgrep não consegue ver a origem do texto. Todas as chamadas do helper no arquivo (linhas 38 a 84) passam literais fixos, como `"SELECT COUNT(*) FROM leitores"` e `"ALTER TABLE leitores DROP COLUMN cpf"`. Os únicos valores variáveis (`cifrado`, `indice`, `id`) são enviados como parâmetros (`@cifrado`, `@indice`, `@id`), e não entram no texto SQL. Nenhuma entrada externa chega a esse código, pois ele roda só na migração de inicialização. Por isso não há caminho de injeção.

## Achados de dependências

| Pacote | Versão | Severidade | Tratamento |
|---|---|---|---|

Nenhum pacote vulnerável foi encontrado nos seis projetos analisados. Por isso a tabela não tem linhas, e nenhum achado precisou de tratamento.

Saída bruta do comando (`dotnet list backend/Tomia.slnx package --vulnerable --include-transitive`):

```text
O projeto fornecido `Api` não tem nenhum pacote vulnerável, considerando as fontes atuais.
O projeto fornecido `Application` não tem nenhum pacote vulnerável, considerando as fontes atuais.
O projeto fornecido `Domain` não tem nenhum pacote vulnerável, considerando as fontes atuais.
O projeto fornecido `Infrastructure` não tem nenhum pacote vulnerável, considerando as fontes atuais.
O projeto fornecido `Tomia.IntegrationTests` não tem nenhum pacote vulnerável, considerando as fontes atuais.
O projeto fornecido `Tomia.UnitTests` não tem nenhum pacote vulnerável, considerando as fontes atuais.
```

## Achados da imagem Docker

O Trivy encontrou 53 vulnerabilidades: 48 MEDIUM e 5 LOW, nenhuma CRITICAL ou HIGH. Todas estão em pacotes do sistema operacional da imagem base (Ubuntu 26.04). Nenhuma está nas dependências .NET da aplicação (`app/Api.deps.json` e os arquivos de runtime do ASP.NET Core e do .NET), que não têm vulnerabilidades. O Trivy não informa versão corrigida para nenhum dos 53 achados.

| Pacote | Versão instalada | Severidade | Identificadores | Tratamento |
|---|---|---|---|---|
| `dash` | 0.5.12-12ubuntu3 | MEDIUM | CVE-2026-102473, CVE-2026-102474 | Aceito (ver justificativa) |
| `gcc-16-base`, `libgcc-s1`, `libstdc++6` | 16-20260322-1ubuntu1.1 | MEDIUM | CVE-2026-114690, CVE-2026-114691, CVE-2026-115455, CVE-2026-115456, CVE-2026-125709 | Aceito (ver justificativa) |
| `libc-bin`, `libc-gconv-modules-extra`, `libc6` | 2.43-2ubuntu2.8 | MEDIUM | CVE-2026-121757, CVE-2026-145112, CVE-2026-146837, CVE-2026-146838 | Aceito (ver justificativa) |
| `libicu78` | 78.2-2ubuntu1.1 | MEDIUM | CVE-2026-137326 | Aceito (ver justificativa) |
| `libssl3t64`, `openssl` | 3.5.5-1ubuntu3.8 | MEDIUM | CVE-2026-120666, CVE-2026-121481, CVE-2026-35190, CVE-2026-84785, CVE-2026-88822, CVE-2026-95690 | Aceito (ver justificativa) |
| `gpgv` | 2.4.8-4ubuntu3.2 | LOW | CVE-2026-105712 | Aceito (ver justificativa) |
| `libsystemd0`, `libudev1` | 259.9-0ubuntu0.1 | LOW | CVE-2026-40228 | Aceito (ver justificativa) |
| `login.defs`, `passwd` | 1:4.17.4-2ubuntu3.2 | LOW | CVE-2024-56433 | Aceito (ver justificativa) |

**Justificativa da aceitação.** Os 53 achados estão no sistema operacional da imagem base, que este projeto não altera diretamente. O Trivy não informa versão corrigida para nenhum deles, então não há atualização de pacote que os resolva nesta data. A aplicação usa parte desses pacotes de forma indireta: o .NET usa OpenSSL (`libssl3t64`) para TLS no Linux e ICU (`libicu78`) para globalização. Por isso o risco não é zero. A aceitação se apoia em três fatos: não há correção disponível; a API roda com usuário não privilegiado (`USER app` no Dockerfile); e a exposição depende de cada CVE, que não foi analisado individualmente. Os achados serão reavaliados em cada nova construção da imagem, pois a imagem base pode receber correções do fornecedor. Se aparecer correção para algum achado, ele deve sair da aceitação: a correção vem pela atualização da imagem base, e a tabela deve ser revisada.

## Aceitação de risco

Aceitos nesta análise:
- O falso positivo de SQL injection descrito na seção SAST.
- Os 53 achados da imagem Docker descritos na seção de imagem, pela justificativa registrada.

Nenhum achado de dependências foi aceito, pois não houve achados.

## Como reproduzir

Na raiz do repositório:

```bash
semgrep scan --config p/csharp backend/src
dotnet list backend/Tomia.slnx package --vulnerable --include-transitive
docker build -f backend/Dockerfile -t tomia-api:scan-08 backend
trivy image --scanners vuln tomia-api:scan-08
```

O resultado depende das fontes, das regras e dos bancos de vulnerabilidades consultados no momento da execução. Uma análise nova pode produzir achados que não existem nesta data, por isso a data e o commit do cabeçalho identificam a versão deste relatório.
