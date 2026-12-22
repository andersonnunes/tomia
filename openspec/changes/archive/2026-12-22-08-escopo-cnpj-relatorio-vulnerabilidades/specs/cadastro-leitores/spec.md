# Spec Delta

## ADDED Requirements

### Requirement: Documento de identificação restrito a CPF
O sistema SHALL identificar leitores somente por CPF. O sistema SHALL NOT aceitar CNPJ como documento de identificação de leitor, pois o público da biblioteca é composto por pessoas físicas.

#### Scenario: CNPJ enviado no cadastro
- **WHEN** um administrador envia um CNPJ no campo de documento de um leitor
- **THEN** o sistema responde com status HTTP 400 e indica o campo de documento como inválido
