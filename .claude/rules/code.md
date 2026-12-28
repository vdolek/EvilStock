---
paths:
  - "src/**"
---

# Code

- Prefer clean, readable code to exhaustive correctness: no check of what the types already rule
  out, no `try`/`catch` that only rethrows, no argument validation inside an internal function.
- A function or type may serve one caller when it names a step or a result; no pass-through wrapper.
- No machinery before a caller needs it; a one-line comment marks what is deferred.
- Security functions (cryptography, signature verification, parsing for a security decision) come
  from official, mainstream libraries; never hand-rolled.
- Fix an analyzer, lint or type finding in the code; never suppress one or relax a rule to get a
  build green.
- A library, tool or image that is actively maintained and widely used may be added without asking.
- The owner decides first on any other library, tool or image, a destructive change to stored data, a
  change to authentication or the security headers, and a rewrite of something that works.
