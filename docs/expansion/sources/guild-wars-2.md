# Guild Wars 2 trading post API terms record

Task: EXP-048. Date of the record: 2026-12-18. Decisions applied: DATA-1, DATA-3, DATA-4, DATA-5, DATA-6.

**Verdict: permitted with conditions.** The endpoints are documented, free and need no key. The ArenaNet Content Terms of Use, which govern API use, could not be read in this sandbox, so display stays off until EXP-028 reads them (condition 1).

## How this record was made

- The fetch tool was used on 2026-12-18. The sandbox proxy blocks most websites, and the tool served stored copies without dates ("retrieved_at: unknown").
- Nothing was guessed: where a page could not be read the result is written "not verified" with the reason.

## Owner permission

`docs/expansion/owner-permissions.md` has no row for Guild Wars 2. None is needed: `docs/08-data-sources-and-compliance.md` section 4 gives "No" in the "Ask first" column for this source.

## Sources read

| Page | URL | Result |
|---|---|---|
| API terms of use (community wiki) | `https://wiki.guildwars2.com/wiki/API:Terms_of_Use` | Read (stored copy). Says only: "Any use of the APIs must comply with ArenaNet's Content Terms of Use and Website Terms of Use." No text on attribution, commercial use, advertising or rate limits. |
| ArenaNet Content Terms of Use | `https://www.arena.net/en/legal/content-terms-of-use` (redirect target of `https://www.guildwars2.com/en/legal/guild-wars-2-content-terms-of-use/`) | **not verified: the page could not be read.** The fetch tool returned only page metadata and a request to enable JavaScript. |
| Third-party programs policy | `https://help.guildwars2.com/hc/articles/360013625034` | Read (stored copy). Covers tools that interact with the game; says nothing about API websites, commercial use or advertising. Not a source for this verdict. |
| Commerce prices | `https://wiki.guildwars2.com/wiki/API:2/commerce/prices` | Read (stored copy). |
| Commerce listings | `https://wiki.guildwars2.com/wiki/API:2/commerce/listings` | Read (stored copy). |
| Items | `https://wiki.guildwars2.com/wiki/API:2/items` | Read (stored copy). |
| Best practices | `https://wiki.guildwars2.com/wiki/API:Best_practices` | Read (stored copy). |

The official documentation of the API is the community-maintained Guild Wars 2 wiki; no page on an ArenaNet domain was readable.

## Verify results

| Item | Result |
|---|---|
| `/v2/commerce/prices?ids=` needs no key | Verified: the page lists scope "none". |
| `/v2/commerce/listings` needs no key | Verified: the page lists scope "none". |
| `/v2/items` needs no key | Partly verified: the page lists "Scope: none" but does not say in words that no authentication is needed. |
| 200 identifiers per call | Verified on the best-practices page: "Up to 200 individual IDs can be requested in one request." The prices, listings and items pages do not repeat the number, so it is stated once for the whole API, not per endpoint. Recorded as 200 for all three. |
| Published rate limit | Verified on the best-practices page: 300 requests per minute per IP address, burst 300, refill 5 tokens per second; "If you exceed the rate limit, the API will respond with status code 429." |
| Unit of prices | The pages say prices are "in coins". Copper is the smallest coin (100 copper = 1 silver, 100 silver = 1 gold), but **the word "copper" and the conversion are not on the pages read: not verified.** EXP-028 confirms it against a recorded response (a known item whose price is seen in game). |
| Prices response fields | Verified: `id`, `whitelisted`, `buys` and `sells`, each with `unit_price` and `quantity`. `buys.unit_price` is the highest buy order, `sells.unit_price` the lowest sell offer. |
| Listings response fields | Verified: `id`, `buys`, `sells`; each entry has `listings`, `unit_price`, `quantity`; buys sorted highest first, sells lowest first. |
| Paging, caching headers | Not stated on the pages read: not verified. No history is provided (section 4 of `docs/08`). |
| Content terms: commercial use, advertising, attribution | **not verified**, see above. A 2022 community forum post (`https://en-forum.guildwars2.com/topic/116282-app-development-and-copyright/`) quotes the NCSoft terms as saying an application using the APIs "may be sold or contain in app purchases, but may not compete with us", and that game images are for non-commercial use only. This is hearsay from a community member, not the terms, and is used only to justify conditions 2 and 3. |

## Conditions

1. Class 2 (`docs/08` section 1.3): display is allowed only once the Content Terms of Use have been read and contain no prohibition. EXP-028 reads `https://www.arena.net/en/legal/content-terms-of-use` first, records the result and sets `TermsReviewedOnDate`. Until then `DisplayEnabled` is false; archiving may start (DATA-1). If the terms forbid the use, the verdict becomes "blocked".
2. Request rate: well below 300 per minute per IP. Use at most 1 request per second (`RateLimit:TokenLimit` 1, `TokensPerPeriod` 1, `PeriodSeconds` 1), batches of at most 200 identifiers, and the retry rules of `docs/08` section 1.2 rule 3 on status 429. Never one request per item.
3. No game icons or other ArenaNet images are used (item images omitted), because image use is reported to be non-commercial only and was not verified.
4. Show "Guild Wars 2" and ArenaNet only as plain-text source attribution with the `docs/08` section 5.4 disclaimer; no logos. `AttributionText` is "Item prices: Guild Wars 2 trading post API (ArenaNet)".
5. Only our derived data in paid features (DATA-5, rule E3). The site must not compete with the game or ArenaNet; no money from gambling or skin-betting (POS-5).
6. Archive from the first run (DATA-1): the API has no history.

## Values for the connector (EXP-028)

| Key | Value |
|---|---|
| `TermsUrl` | `https://www.arena.net/en/legal/content-terms-of-use` |
| `TermsReviewedOnDate` | not set: the terms were not read on 2026-12-18 |
| `BaseAddress` | `https://api.guildwars2.com` |
| Endpoints | `/v2/commerce/prices?ids=`, `/v2/commerce/listings?ids=`, `/v2/items?ids=` |
| Batch size | 200 identifiers |
| Published limit | 300 requests per minute per IP; ours 1 per second (condition 2) |
| Price unit | coins; copper conversion to be confirmed from a recorded response |

## Update of 2026-12-22 (EXP-028)

- **Terms.** The ArenaNet page still shows only a request to enable JavaScript, so the terms remain unread and `TermsReviewedOnDate` stays empty. Prices are displayed all the same, under decision DATA-4 as changed by the owner on 2026-12-20: a source without a licence agreement may be used. This replaces condition 1. Conditions 2 to 5 hold.
- **Unit.** Confirmed from live answers: prices are whole copper. A Glob of Ectoplasm answered 1998 (19 silver 98 copper), Eternity about 32,000,000 (3,200 gold).
- **Fees.** 5 percent to list and 10 percent when the item sells, each at least 1 copper (`https://wiki.guildwars2.com/wiki/Trading_Post`).
- **History and volume.** The official interface has neither. They come from DataWars2 (`https://api.datawars2.ie`), a community project without a key: a list of all items with their sales, and daily averages per item. It publishes no terms and no rate limit; we send one request every two seconds and name it on every page that uses its data. Its sales are worked out from changes in the offers. Purchases from sell offers (`sell_sold`) are used; sales to buy orders are not, because a withdrawn order looks like a filled one.
