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
- An exception is logged whole, message and stack included.
- Never log a request or response body.
