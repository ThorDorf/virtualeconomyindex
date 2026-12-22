# EVE Swagger Interface (EVE Online)

Open market orders of five trade hubs, from the publisher. Terms and limits: `docs/expansion/sources/eve-online.md`.

- One connector class per hub, each a marketplace. It reads every page of the region's orders and keeps those in the main station (`EveSwaggerInterface:TradeHubs`).
- A poll stops when the source allows only `MinimumErrorsLeft` more failed requests, because all callers of an address are shut out at zero.
- `IEveItemClient` reads the item list (market groups and names) and the daily trades of a region.
