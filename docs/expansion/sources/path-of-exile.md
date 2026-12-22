# Path of Exile currency exchange terms record

Task: EXP-032. Date of the record: 2026-12-22. Decisions applied: DATA-1, DATA-3, DATA-4, DATA-5, DATA-6, DATA-10, URL-3.

**Verdict: permitted with conditions.** The publisher, Grinding Gear Games, publishes the hourly trades of the in-game currency exchange as a "Public API", without a key or a registered application. The owner's approval of 2026-12-18 covers the use on this site. poe.ninja and the trade-search API are not used.

## How this record was made

- Pages read on 2026-12-22 with the web-fetch tool, which serves stored copies and summarises. Text in quotation marks is the tool's quotation.
- Responses of the exchange itself were read the same way for three hours (26 July 2024, 15 November 2026 and 21 December 2026).
- Nothing was guessed: what could not be read is written "not verified".

## Owner permission

`docs/expansion/owner-permissions.md`, 2026-12-18: "Path of Exile (official developer API and poe.ninja): approved use of their data on the site".

## Sources read

| Page | URL | Result |
|---|---|---|
| Developer documentation, policies | https://www.pathofexile.com/developer/docs | Read |
| API reference, "Currency Exchange" | https://www.pathofexile.com/developer/docs/reference | Read |
| Authorization | https://www.pathofexile.com/developer/docs/authorization | Read |
| Data exports | https://www.pathofexile.com/developer/docs/data | Read: passive trees only, no item names |
| poe.ninja API page | https://poe.ninja/docs/api | Read; not used |

## Verify results

| Item | Result |
|---|---|
| Needs a key | No. `GET https://web.poecdn.com/api/currency-exchange[/<realm>][/<id>]` is labelled "Public API". The scope `service:cxapi` still stands in the list of scopes, but the endpoint answers without it |
| New applications | "We are currently unable to process new applications." Not needed for this endpoint |
| Content | One full hour per answer, all leagues: per market the pair of items, the amounts traded, and the lowest and highest stock and ratio. No trade of the current hour |
| `<id>` | The start of the hour in Unix seconds. `next_change_id` is the next hour, and equals the requested one at the end of the published hours |
| History (DATA-10) | Every hour since 26 July 2024 answers today. "Old entries may be removed later" (paraphrase) |
| Rate limit | No number for this endpoint. Exceeding limits frequently leads to access being revoked |
| Identifiers | Paths of the game's data, for example `Metadata/Items/Currency/CurrencyModValues`. The source gives no names |
| Commercial use | "As a general rule, we cannot allow our Intellectual Property to be used to generate commercial revenue." The page says that this includes selling physical items and copying assets into other games. It does not mention advertising. The owner's approval is the answer for this site |

## Conditions

1. No pictures, texts or other assets of the game. Item names as plain words only.
2. The statement the publisher asks for stands with the source of every price: "This product isn't affiliated with or endorsed by Grinding Gear Games in any way."
3. At most 10 requests in 5 minutes. A published hour is requested once and kept.
4. Paid tier: rule E3 and DATA-5. Prices are never converted to money (URL-3, EXP-033 "Out of scope").
5. If the publisher objects: `Connectors:PathOfExile:Enabled` and `DisplayEnabled` to false the same day (DATA-6).

## Path of Exile 2

Added on 2026-12-22 by the owner's decision (POS-6). Same publisher, same documentation, same endpoint with the realm `poe2` in the path, so the terms and conditions above apply unchanged. Checked with requests on 2026-12-22: answers without a key, about 700 items in the hour from 15:00 UTC. Prices are in Exalted Orbs, the currency most items are traded for there; trades for Divine Orbs are converted. League "Conquerors of Wraeclast", whose first full day was 12 December 2026.

Condition 3 with both games: at most 10 requests in 5 minutes for Path of Exile and 5 for Path of Exile 2.

The item names of both games are typed into configuration. They were taken from the open data export at https://repoe-fork.github.io/ and are used as plain words only.

## Values for the connector

| Key | Value |
|---|---|
| `TermsUrl` | https://www.pathofexile.com/developer/docs |
| `BaseAddress` | https://web.poecdn.com/ |
| Endpoint | `api/currency-exchange/{hour}` |
| Price unit | Chaos Orb of the league (`POECHAOS`) |
| League | "Covens", since 13 November 2026, 19:00 UTC |
