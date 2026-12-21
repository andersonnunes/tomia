# Tasks

## 1. Domínio

- [x] 1.1 Implementar o agregado `Reserva` com status `ativa | atendida | concluída | cancelada | expirada`, referenciando livro e leitor, e verificar com testes unitários das transições válidas.
- [x] 1.2 Estender o agregado `Exemplar` com o estado `reservado` e o método de reserva para um leitor, e verificar com testes unitários que emprestar um exemplar reservado a outro leitor é rejeitado e que a contagem de disponíveis exclui exemplares reservados.
- [x] 1.3 Implementar a regra de posição na fila por data de criação, e verificar com teste que a ordem não muda após cancelamento de um item intermediário.

## 2. Persistência

- [x] 2.1 Criar migração para reservas com índice por livro e status, e verificar que a migração roda em banco vazio.
- [x] 2.2 Implementar repositório de reservas, e verificar com teste de integração contra PostgreSQL que a fila retorna os leitores na ordem de criação.

## 3. Casos de uso

- [x] 3.1 Implementar a criação de reserva com as regras de livro indisponível, reserva duplicada e leitor com empréstimo atrasado (422), e verificar com testes de aplicação que cada caso retorna o erro correto.
- [x] 3.2 Implementar o atendimento da fila dentro da transação de devolução, e verificar com teste de integração que devolução com duas reservas ativas reserva o exemplar para o primeiro.
- [x] 3.3 Implementar a retirada de exemplar reservado que registra o empréstimo, e verificar com teste que o leitor da reserva retira e que outro leitor recebe 409.
- [x] 3.4 Implementar a reavaliação de reservas expiradas no início de operações sobre o livro, e verificar com teste que reserva atendida com prazo vencido passa para o próximo da fila.
- [x] 3.5 Implementar o cancelamento de reserva pelo leitor dono e pelo administrador, e verificar com teste que reserva de outro leitor retorna 404.

## 4. API

- [x] 4.1 Expor as rotas de criação, cancelamento e consulta de reservas com códigos 201, 200, 404, 409 e 422, e verificar com testes de integração de cada código.
- [x] 4.2 Expor a rota de retirada de exemplar reservado, e verificar com teste de integração que a retirada dentro do prazo responde 201.
- [x] 4.3 Atualizar a documentação OpenAPI com as novas rotas e verificar que aparecem no Swagger UI.

## 5. Verificação

- [x] 5.1 Verificar que a cobertura dos pacotes `domain` e `application` continua em 80% ou mais com os testes desta change incluídos.
