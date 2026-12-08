---
paths:
  - "src/Api/**"
  - "src/EvilStock.Host/**"
---

# API and hosting

`EvilStock.Host` is the composition root. One process serves everything: `/api/**` is the API,
`/health/live` and `/health/ready` the probes, every other path returns the Angular app's
`index.html`. Development adds `/openapi/v1.json` and Scalar at `/scalar`.

- Same-origin only, no CORS. Every endpoint needs a signed-in user; `[AllowAnonymous]` marks only
  what SDD-003 leaves open to a signed-out caller.
- Security headers including the CSP come from `SecurityHeadersMiddleware`; only Scalar in
  Development is exempt.
- An unknown path under `/api/` answers 404 as ProblemDetails JSON, never the app's HTML.
- Health responses carry no description or exception detail; `/health/live` checks no dependency.
  `/health/*` is neither traced nor redirected to HTTPS. Outside Development the host runs from
  `dotnet publish` output.
- `EvilBrains:EvilStock:Hosting` adapts the pipeline to what fronts it; see `deploy/README.md`.
- The build-time OpenAPI generation runs `Program.cs` without a database: anything that touches
  the database at startup is skipped when the entry assembly is `GetDocument.Insider`.

## Controllers and contract

- A controller is an `[ApiController]` routed under `api/`, with no constructor; an action takes
  each dependency as a `[FromServices]` parameter. Every action parameter carries an explicit
  binding attribute, in order: `[FromServices]`, `[FromRoute]`, `[FromQuery]`, `[FromBody]`,
  `CancellationToken`.
- An action returns `ActionResult<T>` and declares every response with `[ProducesResponseType]`.
- An action name carries its entity and is unique across the API; it becomes the `operationId`
  the frontend client is named after.
- DTOs are records in `EvilStock.Api.Contract` with `required` properties. Input shape is
  validated by DataAnnotations on the DTO.
- The build writes `src/Api/openapi.json`. A change to a controller or a DTO commits the
  regenerated document in the same commit; `dotnet r check-openapi` fails on a stale one.

## Secrets and logging

- Settings without secrets live in `appsettings.json`, overridden by `EvilBrains__EvilStock__`
  environment variables. Secrets come only from environment variables, never the repository.
- Code logs through `ILogger<T>` with message templates. A log carries identifiers, never
  content: no amounts, account numbers or credentials.
- OpenTelemetry exports over OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set; every exporter
  setting comes from the standard `OTEL_*` variables.
