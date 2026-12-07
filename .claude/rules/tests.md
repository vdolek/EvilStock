# Tests

- A test guards a layering or convention rule no analyzer enforces, a guarantee of the host
  pipeline (security headers, the API's 404, health), non-trivial logic (an algorithm, parsing,
  a calculation), database behaviour (a query, a constraint, a migration) or a fixed bug. One
  behaviour is tested on one layer.
- Never a test asserting markup, CSS classes, texts or layout for their own sake, a pass-through
  read or write, a DTO mapping, or what the compiler, an analyzer or a lint rule enforces.
- A test that reaches the database runs on PostgreSQL started by Testcontainers through
  `TestDatabase`, never on a fake `DbContext`, and asserts the rows it returns; it reads the
  generated SQL only for a rule no result reaches. A pure rule is tested without a database.
- A test of the whole host runs `EvilStockHost`, a `WebApplicationFactory<Program>` in the
  `Testing` environment.
- An assertion message names the broken rule, in a clause, where the assertion alone does not.
- Every page has one smoke render test and a test of each logic it owns, observed through the
  rendered output with Testing Library queries by role and name; the API is answered through
  `provideHttpClientTesting`.
- Playwright covers what only the production build served by the published host shows: the
  content security policy, the fallback to `index.html`, a flow across pages. It runs on the
  desktop and the mobile project.
