---
paths:
  - "src/Api/**"
  - "src/Business/**"
  - "src/Data/**"
  - "src/EvilStock.Host/**"
---

# Server

An exception stands in the repository's own rules.

## API and hosting

- `EvilStock.Host` is the composition root.
- Same-origin only, no CORS anywhere.
- Security headers including the CSP come from `SecurityHeadersMiddleware`.
- A response that carries a secret in its body is excluded from compression.
- Health responses carry no description or exception detail; `/health/live` checks no dependency.
- `EvilBrains:EvilStock:Hosting` adapts the pipeline to what fronts it; see `deploy/README.md`.
- Secrets come only from environment variables, never the repository. `appsettings.Development.json`
  carries values that work only in local development and stays out of the image.
- A controller has no constructor; an action takes each dependency as a `[FromServices]` parameter.
  Every action parameter carries an explicit binding attribute, in order: `[FromServices]`,
  `[FromRoute]`, `[FromQuery]`, `[FromForm]` or `[FromBody]`, `CancellationToken`.

## Layers

- The frontend renders and collects input. It never decides.
- A business service returns the contract DTO; there is no mapping layer.
- A pure rule is a static class with no `DbContext` in sight, tested without one.
- A business write that can fail answers with an outcome enum, alone or as a case of its result
  union; the action maps every member.

## Data

- A query ends in a projection and calls `ToListAsync` once, at the end.
- A read of one row ends in `Single` or `SingleOrDefault`; `First` only where more rows may match.
- A calendar date is `DateOnly` mapped to `date`; a moment in time is a UTC `DateTime`.
- An index only where a query the code issues needs it; a unique index stands as a constraint.
- Reads and writes go through the entity's typed `DbSet`, through SQL only where it cannot say them;
  a `DbContext` never leaves its DI scope.

## Migrations

- Never re-add a migration over its committed snapshot entry. Remove it first
  (`dotnet r remove-migration`), add it again, hand-format the result, and verify with
  `dotnet r generate-sql-script`.
- Rewrite a scaffolded rename by hand as `RenameColumn`, `RenameTable` and `RenameIndex`; rename
  a foreign key through `Sql`.
- A committed migration carries no `/// <inheritdoc />`.
- The runtime registration and `ApplicationDbContextFactory` both call `UseEvilStockMigrations`.
