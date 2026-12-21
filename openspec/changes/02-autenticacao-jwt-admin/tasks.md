# Tasks

## 1. Configuração

- [x] 1.1 Ler segredo JWT, validade do token e credenciais do administrador a partir de variáveis de ambiente, e verificar que a aplicação não inicia sem o segredo ou com segredo menor que o mínimo definido.
- [x] 1.2 Armazenar a senha do administrador como hash e verificar com teste unitário que a comparação aceita a senha correta e rejeita a errada.

## 2. Emissão de token

- [x] 2.1 Implementar a rota de autenticação que emite JWT com data de expiração, e verificar com teste de integração que credenciais válidas retornam 200 com token decodificável.
- [x] 2.2 Verificar com teste de integração que credenciais inválidas retornam 401 e nenhum token.

## 3. Proteção das rotas

- [x] 3.1 Configurar a autenticação JWT Bearer do ASP.NET Core na camada de API, e verificar com teste que token ausente, malformado, expirado e com assinatura inválida resultam em 401.
- [ ] 3.2 Exigir autenticação por política padrão e marcar como públicas (`AllowAnonymous`) apenas saúde, documentação, a rota de autenticação e consulta do leitor, e verificar com teste que a rota de saúde e a rota de autenticação respondem sem token e que uma rota administrativa de teste responde 401.
- [x] 3.3 Documentar o esquema de segurança (Bearer JWT) na OpenAPI, e verificar que o Swagger UI mostra o campo de autorização.

## 4. Verificação

- [x] 4.1 Verificar que os testes de autenticação passam com o comando de testes do projeto e entram no relatório de cobertura.
