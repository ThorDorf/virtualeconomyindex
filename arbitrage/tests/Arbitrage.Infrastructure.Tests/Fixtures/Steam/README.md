# Steam fixtures

Recorded 2026-12-16 from a logged-in browser session (manual verification V1). Scrubbed: listing ids, asset ids and unowned ids are replaced with placeholder values; no cookies, session ids, Steam identifiers or trade URLs. Order book arrays are trimmed to the first 10 price levels; `cBuyOrders` and `cSellOrders` are the real totals.

| File | Request |
|---|---|
| `priceoverview-fracture-case-eur.json` | `GET /market/priceoverview/?appid=730&currency=3&market_hash_name=Fracture%20Case` |
| `orderbook-load-fracture-case-trimmed.json` | `GET /market/orderbook?q=Load&qp=[730,"Fracture Case"]` (URL-encoded) |
| `getbuyorderstatus-unknown-order.json` | `GET /market/getbuyorderstatus/?sessionid=…&buy_orderid=1` (non-existent order; `success` 8) |
| `market-actions-querymyhistory-sale-and-purchase.json` | `GET /market/actions?q=QueryMyHistory&qp=[0,50]`, two of the 50 items kept: `event_type` 3 (sale) and 4 (purchase) |
| `inventory-730-2-one-case.json` | `GET /inventory/{steamid}/730/2?l=english&count=75`, one asset kept |
