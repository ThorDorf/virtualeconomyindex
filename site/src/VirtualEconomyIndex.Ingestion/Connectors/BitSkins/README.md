# BitSkins connector: not built

Decision of task ING-009 under DATA-4: the connector is built only if the endpoint is officially documented and public. That could not be confirmed on 2026-12-18, so no code, fixture or configuration fragment exists for BitSkins.

- Documentation URL: https://bitskins.com/docs/api (also tried with a trailing slash)
- Date read: 2026-12-18
- Terms URL planned in the task: https://bitskins.com/docs/api

## Verify results

| Item | Result |
|---|---|
| (a) The endpoint is documented and needs no session | Not verified. The documentation page could not be fetched (client error at the site, twice). A web search returned no official BitSkins page. |
| (b) Path and method | Not verified. A fetch of `https://api.bitskins.com/market/insell/730` returned `{"list":[],"created_at":1796504103}`. The fetch tool labelled it a stored copy retrieved 2026-12-05, so it is not a live check, and the list was empty. It shows only that the path may exist; it is not documentation. |
| (c) Field names | Not verified. The stored copy showed `list` and `created_at`; the item fields (`skin_id`, `name`, `price_min`, `price_max`, `price_avg`, `quantity`) were not seen. |
| (d) Price unit | Not verified. No item data was seen. |
| (e) Rate limit | Not verified. |
| (f) Terms on display | Not verified. |

## What would unblock the connector

Someone reads `https://bitskins.com/docs/api` in a browser and confirms that the "in sell" summary for app 730 is documented, needs no `x-apikey` header or session, and states its price unit and limit. Then ING-009 is rerun from the Steps. Otherwise the owner asks BitSkins for a feed in the permission email (data sources section 7).
