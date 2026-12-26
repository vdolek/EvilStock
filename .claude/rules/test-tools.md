---
paths:
  - "src/Tests/**"
  - "src/App/**/*.spec.ts"
---

# Test tools

- A database test starts PostgreSQL through `TestDatabase`, never a fake `DbContext`.
- A test of the whole host runs `EvilStockHost`, a `WebApplicationFactory<Program>` in the
  `Testing` environment.
- A page test queries with Testing Library by role and name and answers the API through
  `provideHttpClientTesting`.
- Playwright runs against the published host; it also covers the fallback to `index.html`.
