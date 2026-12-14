# AGENTS.md

## Visao geral

- Solucao: `Orquestra.sln`
- Back-end: `Orquestra.API`, `Orquestra.Application`, `Orquestra.Domain`, `Orquestra.Infrastructure`, `Orquestra.Utils`
- Banco principal: PostgreSQL via Entity Framework Core
- Arquitetura: Clean Architecture + Vertical Slice
- Comandos: usar PowerShell no Windows

## Back-end

- Adicionar funcionalidades em Use Cases dentro de `Orquestra.Application/UseCases/<Modulo>/<Acao>`.
- Controllers ficam em `Orquestra.API/Controllers`; expor DTOs explicitamente e nao entidades de dominio na API.
- Entidades, enums e contratos persistentes ficam em `Orquestra.Domain`.
- EF Core, mensageria, arquivos, email e integracoes ficam em `Orquestra.Infrastructure`.
- Reutilizar `BaseController`, filtros de autorizacao e `AuthorizeFilter(modules:)`.
- A API exige autenticacao por padrao; marque somente rotas realmente publicas com `[AllowAnonymous]`.
- Toda regra de acesso deve ser validada no back-end. O front-end apenas controla visibilidade.
- Mutacoes via browser passam pelo BFF e precisam encaminhar `Origin`; o webhook Mercado Pago valida assinatura propria.
- Uploads de imagem aceitam PNG, JPEG, GIF, BMP ou WebP; validar assinatura e manter limites de tamanho.
- Operacoes que alteram dados exigem verificacao de usuario vinculado, administracao da empresa e modulo.
- Usar transacoes ou SaveChanges unico quando uma operacao alterar varias entidades.
- Nao pagar ou alterar plano sem uma confirmacao real de pagamento/webhook; nunca confiar apenas no front-end.
- Mensagens de erro sao centralizadas em `SystemConsts.Warnings`; nao duplicar textos novos sem necessidade.
- Executar:
  - `dotnet build Orquestra.sln`
  - `$env:DOTNET_TEST_RUNNER = 'Microsoft.Testing.Platform'`
  - `dotnet test --project Orquestra.UnitTests/Orquestra.UnitTests.csproj`
  - `dotnet test --project Orquestra.IntegrationTests/Orquestra.IntegrationTests.csproj`

## Qualidade

- Mudar somente arquivos relacionados a tarefa.
- Preservar os contratos entre back-end e front-end.
- Criar testes para alteracoes de autenticacao, autorizacao, faturamento e operacoes criticas.
- Validar no menor escopo antes de executar suites completas.