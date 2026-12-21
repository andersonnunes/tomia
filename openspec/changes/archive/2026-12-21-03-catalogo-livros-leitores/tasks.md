# Tasks

## 1. Domínio: value objects

- [x] 1.1 Implementar o value object `Cpf` com validação de dígitos verificadores, e verificar com testes unitários que CPF válido é aceito e CPF com dígito errado é rejeitado.
- [x] 1.2 Implementar o value object `Isbn` com validação de ISBN-13, e verificar com testes unitários que ISBN válido é aceito e ISBN com dígito errado é rejeitado.
- [x] 1.3 Implementar a máscara de CPF para respostas, e verificar com teste que `123.456.789-09` vira mascarado com os três últimos dígitos.

## 2. Domínio: agregados

- [x] 2.1 Implementar o agregado `Livro` com título e autor, e verificar com testes unitários de criação e atualização.
- [x] 2.2 Implementar o agregado `Exemplar` com estado `disponível | emprestado` e métodos que validam a transição (o estado `reservado` é acrescentado em `05-reserva-livros`), e verificar com testes unitários que emprestar um exemplar já emprestado é rejeitado.
- [x] 2.3 Implementar o agregado `Leitor` com nome e CPF, e verificar com testes unitários de criação e atualização de nome.

## 3. Persistência

- [x] 3.1 Criar migrações para livro, exemplar e leitor com índice em `(livro_id, estado)` e restrição de unicidade em ISBN e CPF, e verificar que a migração roda em banco vazio.
- [x] 3.2 Implementar repositórios de livro, exemplar e leitor, e verificar com testes de integração contra PostgreSQL que a unicidade de ISBN e CPF é respeitada pelo banco.

## 4. Casos de uso e API

- [x] 4.1 Implementar casos de uso de cadastro, consulta, atualização, remoção e listagem de livros e leitores, e cadastro de exemplares, e verificar com testes de aplicação que o estoque retorna total e disponíveis corretos e que a remoção de livro com exemplar emprestado é rejeitada. O teste de remoção de leitor com empréstimo ativo fica pendente até `04-emprestimo-devolucao`.
- [x] 4.2 Expor as rotas REST de livros, exemplares e leitores com paginação e códigos 201, 204, 400, 404 e 409, e verificar com testes de integração de cada código.
- [x] 4.3 Garantir que as rotas administrativas exigem autenticação, e verificar com teste que uma chamada sem token recebe 401 (depende de `02-autenticacao-jwt-admin`).

## 5. Verificação

- [x] 5.1 Verificar que a cobertura dos pacotes `domain` e `application` atinge 80% com o comando de cobertura definido em `01-base-backend-infra`.
- [x] 5.2 Atualizar a documentação OpenAPI com as novas rotas e verificar que aparecem no Swagger UI.
