---
paths:
  - "src/**/*.cs"
---

# C#

- `ArgumentNullException.ThrowIfNull` never guards a non-nullable parameter.
- No suffix that repeats what the name or its type already says, `Async` included. Exceptions: a
  genuine sync/async pair on one surface, and names not ours to choose (`SendAsync`,
  `DisposeAsync`, `OnAfterRenderAsync`).
- A name says the thing itself; no `Application` prefix outside the `ApplicationDbContext` types.
- An identifier names its entity: `invoiceId`, never bare `id`, `entityId` if generic; `Id` on the
  entity itself.
- A method name carries its entity: `ListInvoices`, `CreateInvoice`. A static class already naming it
  keeps the short name.
- `Parse` throws on invalid input; `ParseOrDefault` returns the default.
- An enum is always text: a PostgreSQL enum type in the database, its name in the API, read by the
  framework's own converter and binder; JSON refuses a number. Nothing stores, sends, indexes by or
  derives a key from its numeric value; the order of declaration decides only how values sort.
- A switch over an enum of ours names every member; the default arm throws `UnreachableException`.
- Every class resolved from DI is `internal sealed` and consumed through an interface; a public
  consumer gets a public interface with an internal implementation. Exceptions: types the framework
  instantiates by concrete type or with no service role — controllers, `DelegatingHandler`
  subclasses, middleware, the `DbContext`, interceptors, exceptions, DTO and options records, static
  helpers.
- One type per file.
- A convention is configured over the whole model, never property by property.
- Required beats nullable; a property is nullable only where the domain allows its absence.
- A member carries a block body; an arrow body only for a property or indexer on one line.
- A chain of two or more calls puts every call on its own line; the first shares the opening line
  only when it just produces the value the rest works on. A property access is not a call.
- Never a static method that takes what the instance already holds.
- Resolve a service into a local, then call it; never chain off `GetRequiredService<T>()`.
- A namespace and an assembly carry the `EvilBrains.*` prefix, longer than the folder suggests.
- A test that reaches the database runs on PostgreSQL started by Testcontainers and asserts the rows
  it returns; it reads the generated SQL only for a rule no result reaches.
