# Spec Delta

## ADDED Requirements

### Requirement: Limite de requisições na consulta do leitor
O sistema SHALL limitar a frequência de consultas públicas de empréstimos por origem. Ao exceder o limite na janela de tempo, o sistema SHALL responder com status HTTP 429 sem consultar o CPF informado.

#### Scenario: Consultas dentro do limite
- **WHEN** uma origem faz consultas de empréstimos abaixo do limite na janela de tempo
- **THEN** o sistema responde conforme o contrato da consulta do leitor

#### Scenario: Limite excedido na consulta
- **WHEN** uma origem excede o limite de consultas de empréstimos na janela de tempo
- **THEN** o sistema responde com status HTTP 429 e não informa se o CPF está cadastrado

#### Scenario: Contrato preservado para CPF não cadastrado
- **WHEN** uma origem dentro do limite consulta um CPF não cadastrado
- **THEN** o sistema continua respondendo com status HTTP 404
