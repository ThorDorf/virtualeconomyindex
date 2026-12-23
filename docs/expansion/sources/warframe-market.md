# warframe.market terms record (Warframe)

Task: EXP-050. Date of the record: 2026-12-18. Decisions applied: DATA-1, DATA-3, DATA-4, DATA-5, DATA-6.

**Verdict: permitted with conditions.** The owner has approved use of the data. The published terms text and the official version 2 documentation could not be read in this sandbox, so the conditions below apply until EXP-034 re-reads them.

## How this record was made

- The fetch tool was used on 2026-12-18. The sandbox proxy blocks most websites, and the tool served stored copies without dates (copy dates are given per source below).
- Nothing was guessed: where a page could not be read the result is written "not verified" with the reason.

## Owner permission

`docs/expansion/owner-permissions.md`, row dated 2026-12-18: "warframe.market (Warframe)", answer "Approved use of their data on the site", recorded from the owner in the project thread. No conditions are attached to that row.

## Verify results

| Item | Result |
|---|---|
| Terms of service, `https://warframe.market/tos` (the `/terms` address failed) | **not verified: the page could not be read.** The fetch tool returned only the page title and metadata, no terms text. Nothing is known about rules on API use, commercial use, advertising or attribution. |
| Official version 2 documentation | **not verified: no official page could be read.** Searches found no official documentation page the tool could open. |
| Version 2 base address | Verified from a third-party OpenAPI 3.0.3 specification (`https://gist.github.com/TobiTenno/64f894cd6cbaf2ff64cc0aa977352cc5`, stored copy of 2026-11-30): `https://api.warframe.market/v2`, version 2.0.0. The same specification's license field says "Proprietary" and contains no terms. A live request to `https://api.warframe.market/v2/versions` returned JSON (apiVersion 0.25.0, stored copy of 2026-11-14), so the address exists. |
| Authentication | The specification marks some endpoints as needing a login token and says sign-in is for first-party apps only. Public price endpoints needing no key is therefore **not verified**; EXP-034 must confirm it with a recorded response. |
| Rate limit (believed about 3 requests per second) | **not verified as a published limit.** The specification says only "Some endpoints have rate limiting" and to "respect cache headers and implement exponential backoff", with no number. Two third-party sources are consistent with the belief but are not the operator's word: the wf-market client library defaults to 3 requests per second (`https://docs.rs/crate/wf-market/0.3.3`), and the WarMAC troubleshooting page puts it at roughly 3 to 5 per second (`https://warmac.readthedocs.io/en/latest/troubleshooting.html`). The first also reports that being rate limited can last 10 to 15 minutes. |

## Conditions

1. Class 2 (`docs/08` section 1.3): display is allowed only once the terms page has been read and contains no prohibition. EXP-034 reads `https://warframe.market/tos` first, records the result and sets `TermsReviewedOnDate`. If it cannot be read, or forbids the use, `DisplayEnabled` stays false.
2. Request rate: at most 1 request per second (`RateLimit:TokenLimit` 1, `TokensPerPeriod` 1, `PeriodSeconds` 1), below every figure found, with the retry rules of `docs/08` section 1.2 rule 3 and the `Enabled` and `DisplayEnabled` kill switches.
3. Respect cache headers and the `/versions` endpoint for change detection, as the specification advises.
4. Use only endpoints that need no login; never the first-party sign-in.
5. Discard seller names and any personal data before storage (`docs/08` section 1.2 rule 5). Show the source name with a link to `https://warframe.market/` as attribution.
6. Archive from the first run (DATA-1). Show only our derived data in paid features (DATA-5).

## Values for the connector (EXP-034)

| Key | Value |
|---|---|
| `TermsUrl` | `https://warframe.market/tos` |
| `TermsReviewedOnDate` | not set: the terms were not read on 2026-12-18 |
| `BaseAddress` | `https://api.warframe.market/v2` |
| Rate limit | 1 request per second (condition 2) |

## Update of 2026-12-22 (EXP-034)

- **Terms.** Still unread, so `TermsReviewedOnDate` stays empty. Prices are displayed all the same, under decision DATA-4 as changed by the owner on 2026-12-20: a source without a licence agreement may be used. This replaces condition 1.
- **No login.** Confirmed from live answers: the item list, sets, and the best orders per item (`/v2/orders/item/{slug}/top`, for a rank `?rank=5`) need no key.
- **Request rate.** At most 2 per second, below the 3 of the known client libraries. This replaces the 1 per second of condition 2.
- **Unit.** Whole platinum. Frost Prime Set was offered at 50, Arcane Energize at 8 unranked and 120 at rank 5.
- **History.** warframe.market publishes 90 days per item. `https://relics.run/history/` keeps the same daily figures for every item in one file per day, since 2021-09-12. We read the last 365 days from there and name it on every page that uses it. Only closed trades are used, not the averages of open orders. It publishes no terms and no rate limit; we send at most one request per second.
