---
paths:
  - "src/Api/**"
  - "src/Business/**"
  - "src/Data/**"
---

# Layers

```
App → (HTTP) → Api → Business → Data ← Data.Migrations
                ↓        ↓        ↓
          Api.Contract → Domain ←─┘
```

`EvilStock.Host` composes the rest. `Tests/EvilStock.Tests/Architecture/LayerTests` pins every
arrow. What it cannot see:

- The frontend renders and collects input. It never decides.
- A controller calls a business service and maps its result; it never reaches the `DbContext`.
- A business service returns the contract DTO — no second model set, no mapping layer.
- One business service per feature, scoped, behind an interface. It uses the scoped
  `ApplicationDbContext` directly; there is no repository per entity.
- Entities are schema only. A pure rule is a static class in `EvilStock.Domain` with no
  `DbContext` in sight, tested without one.
- A business write that can fail answers with an outcome enum, alone or as a case of its result
  union; the action maps every member.

## Queries

- A query ends in a projection into the contract DTO and calls `ToListAsync` once, at the end.
- A read of one row ends in `Single` or `SingleOrDefault`; `First` only where more rows may match.
- A list has an order key no two rows can tie on.
