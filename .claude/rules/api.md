---
paths:
  - "src/Api/**"
  - "src/EvilStock.Host/**"
---

# API and hosting

Development adds `/openapi/v1.json`.

- Every endpoint needs a signed-in user; `[AllowAnonymous]` marks only
  what SDD-003 leaves open to a signed-out caller.
- Only Scalar in Development is exempt from the security headers.
- An unknown path under `/api/` answers 404 as ProblemDetails JSON, never the app's HTML.
- `/health/*` is not redirected to HTTPS. Outside Development the host runs from `dotnet publish`
  output.
- The build-time OpenAPI generation runs `Program.cs` without a database: anything that touches
  the database at startup is skipped when the entry assembly is `GetDocument.Insider`.

## Controllers and contract

- A controller is an `[ApiController]` routed under `api/`. An upload binds a form record in
  `EvilStock.Api` holding the `IFormFile`.
- An action returns `ActionResult<T>` and declares every response with `[ProducesResponseType]`.
- An action name carries its entity and is unique across the API; it becomes the `operationId`
  the frontend client is named after.
- DTOs are records in `EvilStock.Api.Contract` with `required` properties. Input shape is
  validated by DataAnnotations on the DTO.
- A change to a controller or a DTO commits the regenerated `src/Api/openapi.json` with it.

## Secrets and logging

- Settings without secrets live in `appsettings.json`, overridden by `EvilBrains__EvilStock__`
  environment variables.
- Code logs through `ILogger<T>` with message templates. A log carries identifiers, never
  content: no amounts, account numbers or credentials.
- OpenTelemetry exports over OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set; every exporter
  setting comes from the standard `OTEL_*` variables.
