# Autenticação e autorização

## Resumo

- A API exige usuário autenticado por padrão. Rotas públicas são marcadas explicitamente com `[AllowAnonymous]`.
- O login gera um JWT no back-end e o entrega em um cookie `HttpOnly`; o token não fica disponível para JavaScript.
- O browser chama o BFF do Next.js, que encaminha o cookie à API.
- A autorização efetiva acontece no back-end. Restrições de tela no frontend servem apenas à navegação e à experiência do usuário.

## Login e sessão

1. O frontend envia as credenciais para `POST /api/bff/api/Auth`.
2. O BFF encaminha a solicitação para `POST /api/Auth`.
3. A API valida as credenciais, cria o JWT e grava o refresh token no servidor.
4. A API responde com o cookie `COOKIE_AUTH_BACK`. O BFF o reaplica no domínio do frontend com `HttpOnly`, `Secure`, `SameSite=Lax` e `Path=/`.
5. Nas próximas solicitações, o navegador envia esse cookie automaticamente ao BFF, que o encaminha à API.

O frontend mantém os dados visuais da sessão apenas em memória. Ao iniciar, consulta `GET /Auth/Me/Simple`; se houver sessão, consulta `GET /Auth/Me?checkExpirationDate=true` para hidratar os dados do usuário. O cookie não deve ser lido nem armazenado em `localStorage` ou `sessionStorage`.

## Renovação e logout

- O `TokenRefreshMiddleware` roda antes da autenticação. Quando o JWT expira, tenta gerar outro usando o refresh token persistido, sem estender a data de expiração absoluta da sessão iniciada no login.
- O JWT Bearer valida assinatura, emissor, audiência e validade. O token renovado também é usado para autenticar a solicitação que disparou a renovação.
- A renovação atualiza o cookie na resposta; o BFF sincroniza no navegador a data de expiração enviada pela API.
- `DELETE /api/bff/api/Auth` encerra a sessão no back-end e o BFF remove o cookie.
- Se a sessão expirar ao navegar para uma rota protegida, o frontend redireciona ao login e mostra um aviso único quando havia uma sessão ativa naquela aba.
- Se a autenticação falhar, a API pode responder `401` (não autenticado) ou `419` (sessão expirada/inválida).

## Autorização

1. **Autenticação padrão:** a política de fallback da API exige usuário autenticado. Uma rota sem `[AllowAnonymous]` não é pública por omissão.
2. **Papéis e módulos:** use `[AuthorizeFilter]` para exigir papéis, módulos ou ambos. Os módulos são consultados para a empresa principal do usuário.
3. **Administrador:** o papel `Administrator` ignora as verificações de papéis e módulos feitas por esse filtro.
4. **Regras de negócio e propriedade:** casos de uso e operações de escrita ainda precisam validar vínculo com a empresa, administração e acesso ao módulo. A existência do filtro não substitui essas verificações.
5. **Frontend:** `proxy.ts` pode redirecionar usuários sem cookie ou sem módulo para melhorar a navegação. Isso não é uma fronteira de segurança: a API sempre precisa proteger a operação.

As operações mutáveis (`POST`, `PUT`, `PATCH` e `DELETE`) também passam pela validação de `Origin` do back-end. A origem precisa corresponder a um frontend permitido ou à própria origem da API. O webhook do Mercado Pago é a exceção a essa validação e verifica sua própria assinatura.

## Rotas públicas relevantes

O atributo `[AllowAnonymous]` é a fonte de verdade; confira o controller antes de assumir que uma rota é pública. Entre os endpoints de autenticação explicitamente públicos estão:

- `POST /api/Auth` — login.
- `GET /api/Auth/Me/Simple` — informa se há sessão e dados básicos disponíveis no token.
- `DELETE /api/Auth` — logout idempotente.
- `POST /api/Auth/Send/RecoverPassword/{email}` — solicita recuperação.
- `GET /api/Auth/Verify/RecoverPassword/{token}` — valida o token de recuperação.

## Onde conferir no código

- Política padrão e ordem dos middlewares: `Orquestra.API/DependencyInjection.cs` e `Orquestra.API/DependencyAppConfiguration.cs`.
- Login e endpoints de sessão: `Orquestra.API/Controllers/AuthController.cs`.
- Validação JWT e leitura do cookie: `Orquestra.Infrastructure/DependencyInjection.cs`.
- Renovação: `Orquestra.API/Middlewares/TokenRefreshMiddleware.cs`.
- Papéis e módulos: `Orquestra.API/Filters/AuthorizeFilter.cs`.
- Proteção por origem: `Orquestra.API/Middlewares/CsrfOriginMiddleware.cs`.
- Hidratação da sessão visual: `Orquestra.Frontend/app/contexts/user.context.tsx`.