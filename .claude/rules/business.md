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

- A controller calls a business service and maps its result; it never reaches the `DbContext`.
- A pure rule in Domain returns its own records; the service maps them onto the contract DTO. No
  other second model set.
- One business service per feature, scoped, behind an interface. It uses the scoped
  `ApplicationDbContext` directly; there is no repository per entity.
- Entities are schema only. A pure rule lives in `EvilStock.Domain`.
- A project with services registers them in its `Bootstrap.cs` through `AddEvilStock…`, and
  maps its endpoints through `MapEvilStock…`; `Program.cs` calls them.
- A private record may nest in its class. Returns and properties hold no tuple.

## Queries

- A query projects into the contract DTO or into a Domain rule's input.
- A list has an order key no two rows can tie on.
