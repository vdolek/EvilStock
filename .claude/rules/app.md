---
paths:
  - "src/App/**"
---

# Frontend

`EvilStock.App` is an Angular single-page application: standalone components, zoneless, strict
TypeScript and templates. A page lives in `src/app/pages/<name>/`, is loaded lazily from
`app.routes.ts` with `loadComponent` and renders inside the layout in `src/app/shell/`.

- State lives in signals (`signal`, `computed`, `linkedSignal`); a component takes `input()`,
  `output()` and `model()`, and gets dependencies through `inject()`.
- Templates use `@if`, `@for` and `@switch`. Forms are Signal Forms (`@angular/forms/signals`).
- A file is named per the Angular style guide, without a type suffix: `hello.ts`, `hello.html`,
  `hello.css`, `hello.spec.ts`.
- No `any`, no `@ts-ignore`, no `NgZone`, no inline lint configuration.
- No component or styling library.

## API client

- The API is reached only through the client Orval generates into `src/app/api/generated/` from
  `src/Api/openapi.json`. `pnpm api` regenerates it; `start`, `build`, `test` and `lint` run it
  first. The folder is generated, gitignored and never edited.
- A read goes through the generated `…Resource` function, a write through the generated service.
  Nothing else imports `HttpClient` or `httpResource`.
- A change to the API changes `openapi.json` first (`api.md`); the frontend follows it.

## Styles

- A component's styles live in the stylesheet beside it; app-wide ones in `src/styles/base.css`.
- Every colour and size is a variable from `src/styles/tokens.css`; no inline style.

## Responsive

- Every screen is fully usable on desktop and on mobile, neither secondary; the e2e tests run both.
- Every control — button, input, navigation link — is at least `--control-size` (44 px) high.
- Layout adapts in CSS; never branch layout in TypeScript by viewport.
- A list never scrolls horizontally: a row wraps onto further lines.
- Fixed and sticky edges respect `env(safe-area-inset-*)`.
- A tooltip or hover never carries information alone.
