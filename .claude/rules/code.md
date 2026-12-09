---
paths:
  - "src/**"
---

# Code

- Prefer clean, readable code to exhaustive correctness: no check of what the types already rule
  out, no `try`/`catch` that only rethrows, no argument validation inside an internal method.
- A function or type may serve one caller when it names a step or a result; no pass-through wrapper.
- No machinery before a caller needs it; a one-line comment marks what is deferred.
- Fix an analyzer or lint finding in the code; never suppress one or relax a rule to get a build
  green.
- The owner decides first on a destructive migration, a change to the security headers, a rewrite
  of something that works, and a dependency that is not actively maintained and widely used.

## C#

- `ArgumentNullException.ThrowIfNull` never guards a non-nullable parameter.
- No suffix that repeats what the name or its type already says, `Async` included. Exceptions: a
  genuine sync/async pair on one surface, and names not ours to choose (`SendAsync`,
  `DisposeAsync`).
- A name says the thing itself; no `Application` prefix outside the `ApplicationDbContext` types.
- An identifier names its entity: `portfolioId`, never bare `id`, `entityId` if generic; `Id` on
  the entity itself.
- A method name carries its entity: `ListPortfolios`, `CreatePortfolio`. A static class already
  naming it keeps the short name.
- `Parse` throws on invalid input; `ParseOrDefault` returns the default.
- A switch over an enum of ours names every member; the default arm throws `UnreachableException`.
- Every class resolved from DI is `internal sealed` and consumed through an interface; a public
  consumer gets a public interface with an internal implementation. Exceptions: types the framework
  instantiates by concrete type or with no service role — controllers, middleware, the
  `DbContext`, exceptions, DTO and options records, static helpers.
- A project with services registers them in its `Bootstrap.cs` through `AddEvilStock…`, and
  maps its endpoints through `MapEvilStock…`; `Program.cs` calls them.
- One type per file; a private record may nest in its class. Returns and properties hold no tuple.
- Required beats nullable; a property is nullable only where the domain allows its absence.
- A member carries a block body; an arrow body only for a property or indexer on one line.
- A chain of two or more calls puts every call on its own line; the first shares the opening line
  only when it just produces the value the rest works on. A property access is not a call.
- Never a static method that takes what the instance already holds.
- Resolve a service into a local, then call it; never chain off `GetRequiredService<T>()`.
- A namespace and an assembly carry the `EvilBrains.*` prefix, longer than the folder suggests.
