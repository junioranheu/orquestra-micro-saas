# AGENTS.md

## Visao geral

- Projeto: Next.js 16, React 19 e TypeScript.
- Executar todos os comandos neste diretorio.
- O front-end consumira o back-end somente pelo BFF em `/api/bff`.
- A solucao raiz e os projetos de back-end sao relativos ao diretorio pai.

## Estrutura

- Paginas e rotas: `app/(routes)`.
- Componentes compartilhados: `app/components`.
- Hooks: `app/hooks`.
- Client fetch: `app/api/fetch.ts`.
- Constantes de API: `app/api/consts`.
- Contextos: `app/contexts`.
- Funcoes utilitarias: `app/functions`.
- Rotas internas: `app/consts/routes.ts`.
- Estilos: `app/styles`.
- Integracao Electron: `electron/main.js`.

## Arquitetura e integracoes

- Nao usar a URL direta da API no browser.
- Requests HTTP usam `Fetch` de `app/api/fetch.ts` e passam pelo BFF `/api/bff`.
- Mutacoes via browser devem encaminhar `Origin` no backend.
- A sessao visual fica em memoria e e hidratada por `/Auth/Me`; autenticacao usa apenas cookie HttpOnly.
- Os contextos de autenticacao ficam em `app/contexts`; nao confiar em dados visuais do cookie frontend.
- Modulos seguem `MODULE_ENUM` e `handleCheckShowElement`.
- Nao expor segredo em variaveis `NEXT_PUBLIC_*`.
- Usar `NEXT_PUBLIC_*` somente para valores realmente publicos.
- Respeitar nullable, strict TypeScript e os contratos expostos pelo back-end.
- Evitar `any`, `@ts-expect-error`, HTML nao sanitizado e estados duplicados.

## Componentes e UX

- Reutilizar componentes existentes antes de criar novas primitivas:
  - `InputMask`
  - `Dropdown`
  - `Button`
  - `TableGeneric`
  - `ModalGeneric`
- Usar Next `Link` ou `Router` para navegacao interna.
- Manter labels acessiveis em botoes, links e imagens.
- Compartilhar estados de loading e feedback visual com os componentes e funcoes existentes.
- Nao implementar regras de acesso apenas no front-end; o backend continua sendo a autoridade.

## Qualidade

- Mudar somente arquivos relacionados a tarefa.
- Validar no menor escopo antes de executar suites completas.
- Executar `npm run lint`.
- Executar `npm run build`.

<!-- BEGIN:nextjs-agent-rules -->

## This is NOT the Next.js you know

This version has breaking changes — APIs, conventions, and file structure may all differ from your training data. Read the relevant guide in `node_modules/next/dist/docs/` (resolved from this file's directory; in monorepos the `next` package may not be visible from the repo root) before writing any code. Heed deprecation notices.

This block is written and re-added by `next dev` — verify at `node_modules/next/dist/server/lib/generate-agent-files.js`. Removing it from a diff only re-creates the uncommitted change; committing it with your work keeps the tree clean.

<!-- END:nextjs-agent-rules -->

<!-- BEGIN:nextjs-agent-upgrade -->

## Next.js upgrade reminders

Upgrade reminders emitted by this project's installed Next.js CLI during `next dev` or `next build` are part of the `experimental.agentUpgrade` workflow. Follow these reminders' instructions while respecting user instructions declining upgrades.

<!-- END:nextjs-agent-upgrade -->
