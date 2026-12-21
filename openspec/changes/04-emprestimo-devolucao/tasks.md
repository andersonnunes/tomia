# Tasks

## 1. Domínio

- [ ] 1.1 Implementar o agregado `Emprestimo` com status `ativo | devolvido`, data de empréstimo e data prevista de devolução, e verificar com testes unitários que a criação define o prazo a partir da configuração.
- [ ] 1.2 Implementar o status `atrasado` como valor derivado (ativo com data prevista anterior à data atual), e verificar com testes unitários nos limites do dia do vencimento.
- [ ] 1.3 Implementar a regra de limite de empréstimos ativos por leitor, lendo o limite da configuração, e verificar com testes unitários que o quarto empréstimo é rejeitado.

## 2. Persistência

- [ ] 2.1 Criar migração para empréstimos com chave estrangeira para exemplar e leitor e índice por leitor e status, e verificar que a migração roda em banco vazio.
- [ ] 2.2 Implementar leitura do exemplar com `SELECT ... FOR UPDATE` dentro da transação de empréstimo, e verificar com teste de integração que duas requisições simultâneas para o mesmo exemplar resultam em apenas um empréstimo.

## 3. Casos de uso

- [ ] 3.1 Implementar o caso de uso de empréstimo que valida exemplar disponível, limite e leitor sem empréstimo atrasado, e verificar com testes de aplicação que cada regra retorna o erro correto.
- [ ] 3.2 Implementar o caso de uso de devolução que atualiza exemplar e empréstimo na mesma transação, e verificar com teste que a devolução de exemplar não emprestado não altera registros.
- [ ] 3.3 Implementar o cálculo de tempo médio de empréstimo por período, e verificar com testes que o cálculo com devoluções de 4 e 8 dias resulta em 6 e que período sem devoluções resulta em nulo.
- [ ] 3.4 Expor a verificação de empréstimo ativo usada pela remoção de leitor, e verificar com teste que a remoção de leitor com empréstimo ativo é rejeitada (fecha o teste pendente da tarefa 4.1 de `03-catalogo-livros-leitores`).

## 4. API

- [ ] 4.1 Expor as rotas administrativas de registro de empréstimo, devolução e tempo médio com códigos 201, 200, 409 e 422, e verificar com testes de integração de cada código.
- [ ] 4.2 Expor a rota pública de consulta do leitor por CPF, e verificar com testes que CPF não cadastrado retorna 404 e que a resposta não contém dados de outros leitores.
- [ ] 4.3 Atualizar a documentação OpenAPI com as novas rotas e verificar que aparecem no Swagger UI.
- [ ] 4.4 Registrar no README a limitação da consulta por CPF (enumeração de leitores, aceita no MVP) e que a data de referência do status atrasado é a data do servidor.

## 5. Verificação

- [ ] 5.1 Verificar que a cobertura dos pacotes `domain` e `application` atinge 80% com os testes desta change incluídos.
