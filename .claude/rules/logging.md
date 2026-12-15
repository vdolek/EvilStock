---
paths:
  - "src/**"
---

# Logging

- Only `/api/**`, a background run and what runs inside them are traced. `RequestLoggingMiddleware`
  logs every `/api/**` request with its route, route values, status, duration and user, and adds
  the caller to its span.
- A background run opens its span through `Spans.Source` once it starts real work, after its
  due check and lock.
- Business code logs only an outcome no request entry shows: the counts of an import or a
  download, a lockout, a skipped run. Never a log that an entity was created, changed or deleted.
- A step worth timing is a span through `Spans.Source` with its counts as tags, never a stopwatch
  in a log message.
- An exception is logged whole, message and stack included.
- Never log a request or response body.
