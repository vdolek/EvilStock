---
paths:
  - "src/App/**"
  - "src/app/**"
---

# Frontend

An exception stands in the repository's own rules.

- No library that determines the look of components. A library for layout and positioning is
  allowed.
- A colour or a size is a variable from the design tokens: no literal value outside a breakpoint, no
  inline style.
- One viewport breakpoint; never branch layout in code by viewport.
- A list never scrolls horizontally: a row wraps onto further lines.
- Fixed and sticky edges respect `env(safe-area-inset-*)`.
- A tooltip or hover never carries information alone.
- An unexpected error — an uncaught exception, an unhandled rejection or a 5xx of the API — opens the
  error dialog with a description and details to copy, which never carry the content of a request or
  a response or the parameters of an address. A lost connection, a timeout, an aborted request, a
  module that fails to load, a rejected input and a 5xx the API answers on purpose for an unavailable
  outside source stay a message on the page.
- The app keeps its icons in one place, only the ones it uses.
- TypeScript is strict, without `any` or `@ts-ignore`.
- ESLint without warnings and Prettier check every TypeScript file of ours, locally and in CI.
- `package.json` names an exact version of every package.
