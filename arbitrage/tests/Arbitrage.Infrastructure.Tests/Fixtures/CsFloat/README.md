# CSFloat fixtures

Recorded 2026-12-16 from a logged-in browser session (session cookie, not the API key) for manual verifications V8, V9 and V10. Scrubbed: Steam identifiers, user names, avatars, e-mail, phone, trade URLs and tokens, asset, contract, trade, offer and transaction ids replaced with placeholders; balances and account statistics replaced with round placeholder numbers.

| File | Request |
|---|---|
| `me.json` | `GET /api/v1/me` |
| `me-inventory-one-case.json` | `GET /api/v1/me/inventory` (one element kept; the response is a bare array) |
| `me-trades-verified-sale.json` | `GET /api/v1/me/trades?limit=…&page=…` (one verified sale kept) |
| `users-stall-one-listing.json` | `GET /api/v1/users/{steam_id}/stall?limit=…` (own listings) |
| `listings-id-buy-orders.json` | `GET /api/v1/listings/{listing_id}/buy-orders?limit=3` (public bid book, aggregated by price) |
| `me-transactions-sale-lifecycle.json` | `GET /api/v1/me/transactions?limit=…&page=…`: `contract_sold` → `trade_verified`, plus a `fine` |
