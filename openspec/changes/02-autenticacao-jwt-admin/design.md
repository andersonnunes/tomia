# Design

## Context

Estrutura em camadas e banco vêm de `01-base-backend-infra`. As rotas administrativas que esta change protege são criadas em `03-catalogo-livros-leitores`, `04-emprestimo-devolucao` e `05-reserva-livros`. Motivação em `proposal.md`.

## Goals / Non-Goals

**Goals:**
- Um único mecanismo de proteção aplicado a todas as rotas administrativas, sem repetir verificação em cada controller.
- Segredo e validade do token configuráveis por ambiente.

**Non-Goals:**
- Cadastro de administradores pela API e perfis (papéis) diferentes.
- Refresh token e revogação de token antes da expiração.
- Login social ou OAuth.

## Decisions

**Autenticação JWT Bearer do ASP.NET Core na camada de API.** O handler valida o token antes do controller, e a política padrão exige usuário autenticado. Alternativa rejeitada: validar dentro de cada caso de uso, o que mistura segurança com regra de negócio e é fácil de esquecer.

**Assinatura HS256 com segredo em variável de ambiente.** Simples para um MVP com um único serviço. Alternativa: RS256 com par de chaves, mais útil quando outros serviços validam tokens, o que não é o caso aqui.

**Administrador único definido por configuração.** Um usuário administrativo com senha em hash, carregado de variável de ambiente, sem tabela de usuários. Justificativa: o enunciado pede JWT nas APIs administrativas, não gestão de usuários. Premissa a confirmar.

**Validade curta do token.** Expiração em 60 minutos por padrão, configurável. Sem refresh token no MVP.

**Proteção por padrão.** Toda rota exige autenticação (`FallbackPolicy`); só saúde, documentação, a rota de autenticação e consulta do leitor recebem `AllowAnonymous`. Uma rota nova fica protegida mesmo que ninguém lembre de configurá-la.

## Risks / Trade-offs

- [Segredo JWT fraco ou padrão em produção] → Aplicação não inicia sem o segredo; segredo mínimo de tamanho validado na inicialização.
- [Administrador único com senha em variável de ambiente] → Aceitável para o MVP; registrar como limitação no README.
- [Token sem revogação] → Expiração curta mitiga; revogação fica para evolução futura.
