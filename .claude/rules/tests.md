# Tests

- A test guards a layering or convention rule no analyzer enforces, a security boundary, a guarantee
  of the host pipeline, non-trivial logic (an algorithm, parsing, a calculation), the behaviour of
  stored data (a query, a constraint, a migration, an upgrade) or a fixed bug. One behaviour is
  tested on one layer.
- A behaviour change in one of these categories carries a test.
- Never a test asserting markup, CSS classes, texts or layout for their own sake, a pass-through read
  or write, a DTO mapping, or what the compiler, an analyzer or a lint rule enforces.
- Every page has one smoke render test per mode it has (view, edit, new) and a test of each logic it
  owns, observed through the rendered output.
- Stored data is tested on the real engine or its full in-memory implementation, never on a mocked
  data layer. A pure rule is tested without it.
- An assertion message names the broken rule, in a clause, where the assertion alone does not.
- Playwright covers what only the production build shows: the security headers, offline use, a flow
  across pages. It runs on the desktop and the mobile project.
