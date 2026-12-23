# EVE Online source verification record (EVE Swagger Interface)

Task: EXP-026. Date of the record: 2026-12-22. It adds to point 2 of `docs/expansion/sources/game-currencies.md` (EXP-013), which holds the terms.

## Verdict

**permitted with conditions.** The Developer License Agreement (`https://developers.eveonline.com/license-agreement`, read again on 2026-12-22) allows general advertisements that do not interfere with the application (section 4.4) and forbids charging for access (sections 4.1 and 4.2).

Conditions:
1. No paid feature, subscription, export or affiliate-priced access uses EVE Online data (rule E3).
2. The copyright notice of section 7.1 is shown. It stands in `content/articles/how-we-measure-eve-online-prices.md`.
3. No logos, ship renders or item icons. Item names are plain text.
4. Never authenticated endpoints, never data of a character or corporation.

## Live answers, 2026-12-22

| Item | Result |
|---|---|
| Orders | `/latest/markets/{region}/orders/?order_type=all&page=N`, 1,000 orders per page, page count in `X-Pages`: The Forge 427, Domain 196, Sinq Laison 127, Metropolis 125, Heimatar 78 |
| Limit of the orders route | `X-Ratelimit-Limit: 12000/15m`, 2 tokens per answered request. One round over the five hubs costs about 1,900 tokens; the connector runs every two hours |
| Other routes | the older error limit, `X-ESI-Error-Limit-Remain: 100` per minute. The connector stops at 20 |
| History | `/latest/markets/{region}/history/?type_id=N`, up to 416 days with `average`, `highest`, `lowest`, `order_count`, `volume`; an unknown type answers 404 |
| Market groups | 2,127; items carry their group, names come from `POST /latest/universe/names/` (1,000 at a time) |
| Stations | 60003760 Jita, 60008494 Amarr, 60011866 Dodixie, 60004588 Rens, 60005686 Hek, confirmed with `/latest/universe/stations/{id}/` |
| PLEX | traded in the region 19000001 for the whole game since 2025-07-07, so it is not among the orders of the hubs. Read with Jita (`EveSwaggerInterface:GlobalMarket`) |

Seen on 2026-12-22: the market group 9 (Ship Equipment) is answered with an empty name, so the name stands in `EveSwaggerInterface:MarketGroupNames`. `POST /universe/names/` refuses a body without a length.
