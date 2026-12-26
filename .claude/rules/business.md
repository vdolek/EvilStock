---
paths:
  - "src/Api/**"
  - "src/Business/**"
  - "src/Data/**"
---

# Layers

```
App → (HTTP) → Api → Business → Data ← Data.Migrations
                ↓   ↙    ↓        ↓
          Api.Contract → Domain ←─┘
```

`EvilStock.Host` composes the rest. Beyond the arrows:

- The frontend renders and collects input. It never decides.
- A controller calls a business service and maps its result; it never reaches the `DbContext`.
- A business service returns the contract DTO. A pure rule in Domain returns its own records; the
  service maps them onto the DTO. No other second model set, no mapping layer.
- One business service per feature, scoped, behind an interface. It uses the scoped
  `ApplicationDbContext` directly; there is no repository per entity.
- Entities are schema only. A pure rule is a static class in `EvilStock.Domain` with no
  `DbContext` in sight.
- A project with services registers them in its `Bootstrap.cs` through `AddEvilStock…`, and
  maps its endpoints through `MapEvilStock…`; `Program.cs` calls them.
- A private record may nest in its class. Returns and properties hold no tuple.
- A business write that can fail answers with an outcome enum, alone or as a case of its result
  union; the action maps every member.

## Queries

- A query ends in a projection into the contract DTO or into a Domain rule's input, and calls
  `ToListAsync` once, at the end.
- A read of one row ends in `Single` or `SingleOrDefault`; `First` only where more rows may match.
- A list has an order key no two rows can tie on.
