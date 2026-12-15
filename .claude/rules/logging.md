---
paths:
  - "src/**"
---

# Logging

- Only `/api/**` is traced. `RequestLoggingMiddleware` logs every `/api/**` request with its
  route, route values, status, duration and user, and adds the caller to its span.
- Never log a request or response body.
