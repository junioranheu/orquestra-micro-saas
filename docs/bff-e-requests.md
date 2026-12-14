# BFF e requests

## Objetivo e caminho

O BFF (*Backend For Frontend*) é um endpoint do Next.js que recebe requests do navegador e encaminha para a API .NET:

```text
Browser → Next.js (/api/bff/...) → API .NET
```

O frontend deve chamar a API pelo BFF, não por uma URL direta da API. A base usada pelo cliente é `/api/bff`, definida em `Orquestra.Frontend/app/api/fetch.ts`.

Por exemplo:

```text
Browser: /api/bff/api/Client
API:     {NEXT_PUBLIC_API_URL_BASE}/api/Client
```

O BFF usa `NEXT_PUBLIC_API_URL_BASE` no servidor Next.js como endereço da API. Essa variável contém uma URL, não deve conter segredos.

## Como fazer requests no frontend

- Prefira os métodos `Fetch.get`, `Fetch.post`, `Fetch.put`, `Fetch.delete` e `Fetch.postIFormFile` de `app/api/fetch.ts`.
- Use as constantes de endpoint em `app/api/consts`.
- O `Fetch` serializa JSON, suporta `FormData`, envia `credentials: 'include'` e trata loading, erros HTTP, downloads e mensagens.
- Para upload, envie `FormData` com `isFormData: true` ou use `postIFormFile`; não defina manualmente o `Content-Type` multipart, pois o navegador precisa incluir o boundary.
- Para chamadas de hidratação de sessão, `suppressUnauthorizedDialog` evita mostrar o alerta de autenticação durante a checagem silenciosa.

## O que o BFF encaminha

O handler `app/api/bff/[...path]/route.ts` aceita `GET`, `POST`, `PUT`, `PATCH` e `DELETE`. Ele:

1. Junta o caminho recebido ao endereço da API e preserva a query string.
2. Encaminha `Accept`, `Content-Type`, `Origin` e `x-internal-key`, se presentes.
3. Encaminha manualmente apenas o cookie `COOKIE_AUTH_BACK` para autenticar a chamada.
4. Encaminha o corpo para métodos diferentes de `GET` e `HEAD`.
5. Devolve status, corpo e a maioria dos headers da API.

`Host` e `Referer` não são repassados. Headers de resposta de transporte/compactação também são filtrados; `Set-Cookie` não é encaminhado diretamente ao browser.

## Cookies e autenticação

O cookie de autenticação é `HttpOnly`, portanto o código cliente não pode lê-lo. O BFF examina os cookies emitidos pela API e sincroniza somente `COOKIE_AUTH_BACK` como cookie same-origin, com `HttpOnly`, `Secure`, `SameSite=Lax` e `Path=/`, preservando a data de expiração que a API definiu. Cookies de outros tipos não são retransmitidos pelo handler.

Não inclua JWT em `localStorage`, `sessionStorage`, parâmetros de URL nem headers montados no código cliente. O navegador administra o cookie e o envia ao endpoint same-origin do BFF.

## Limites, origem e erros

- O handler do BFF rejeita corpos maiores que **12 MiB** com `413`. A API também configura o limite de corpo/multipart em 12 MiB; respeite o limite menor em fluxos de upload.
- O `Origin` é encaminhado para que a API valide requests mutáveis como proteção contra CSRF. CORS é uma configuração separada e não substitui essa validação.
- Se não conseguir conectar à API, o BFF responde `502`. Excesso de corpo resulta em `413`.
- Respostas `401` e `419` indicam autenticação ausente/inválida ou sessão expirada; `403` indica falta de permissão; `429` indica rate limit.
- Para respostas `5xx`, o `Fetch` usa o header `X-Request-Id` para apresentar um identificador ao suporte. Esse identificador também aparece nos logs da API.

## Verificação de acesso a páginas

O `proxy.ts` do Next.js pode consultar diretamente a API, do servidor para o servidor, para verificar módulos antes de permitir algumas páginas e atualizar o cookie renovado. Esse fluxo é uma proteção de navegação/UX. Ele não substitui a autenticação, autorização e validação de regras de negócio em cada endpoint da API.

## Onde conferir no código

- Wrapper HTTP do frontend e base do BFF: `Orquestra.Frontend/app/api/fetch.ts`.
- Handler/proxy: `Orquestra.Frontend/app/api/bff/[...path]/route.ts`.
- Endpoints do frontend: `Orquestra.Frontend/app/api/consts`.
- Proteção de navegação: `Orquestra.Frontend/proxy.ts`.
- Limites de corpo e CSRF no back-end: `Orquestra.API/DependencyInjection.cs` e `Orquestra.API/Middlewares/CsrfOriginMiddleware.cs`.