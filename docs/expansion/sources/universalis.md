# Universalis source verification record (Final Fantasy XIV)

Task: EXP-049. Date of the record: 2026-12-18. Decisions applied: POS-6, DATA-1 (see `docs/08-data-sources-and-compliance.md` sections 1 and 4, row Final Fantasy XIV).

## Verdict

**permitted with conditions.**

The owner's permission exists (point 1). The two numbers EXP-030 needs, the rate limit and the maximum identifiers per call, could **not** be verified from a primary source (point 2), so they are conditions, not facts. The no-game-icons rule (point 3) is a decision and is settled.

Conditions for EXP-030:
1. Until the numbers are verified, use the conservative defaults below, in configuration, never in code. Do not raise them without a read of `https://docs.universalis.app/`.
2. EXP-030 re-reads the live documentation when it records its first real response and writes the verified rate limit and maximum identifiers per call into its completion note.
3. No game icons or other Square Enix artwork; item images are omitted (point 3).
4. Credit Universalis with a link to `https://universalis.app/` where its prices are shown (point 4).
5. Send the courtesy message to the Universalis maintainers about volume and advertising (`docs/08` section 4, "ask first" column); no owner task exists for it.

Conservative defaults (not verified, configuration only): at most 2 requests per second, and at most 20 item identifiers per call to `/api/v2/{world}/{itemIds}`. These are deliberately far below what the API is believed to allow.

## How this record was made

- The sandbox blocks direct requests to `universalis.app` and `docs.universalis.app` (HTTP 403 from the proxy). Pages were read with the web-fetch tool, which returns stored copies and summaries, not live responses.
- `https://docs.universalis.app/` is a script-rendered page; the fetch tool saw only its title and a link to `https://universalis.app`. The endpoint documentation, rate limit and identifier limit were therefore not readable.
- Text in quotation marks is exact wording the tool returned.

## Point 1. Owner permission

- Source: `docs/expansion/owner-permissions.md`, row dated 2026-12-18: "Universalis (Final Fantasy XIV)", answer "Approved use of their data on the site", recorded from the owner in the project thread.
- No conditions are attached to the entry. Without it the verdict would be "blocked".

## Point 2. API documentation, terms and "Verify" items

| Item | Result |
|---|---|
| Documentation URL | `https://docs.universalis.app/` (not readable: see above) |
| Terms URL | none found. `https://universalis.app/about` (read 2026-12-18) has no terms of use, licence, rate limit or commercial-use statement |
| Date read | 2026-12-18 |
| Documented rate limit | **not verified: documentation page unreadable from the sandbox.** A third-party directory (`https://matrix-db-api-directory.pages.dev/api/universalis`) says only to avoid polling more than once every few seconds and gives no number; it is not a primary source |
| Maximum identifiers per call | **not verified: documentation page unreadable from the sandbox.** Nothing read states a number |
| Authentication | none required (third-party directory; not verified at the source) |

What was read at the source:
- `https://universalis.app/about`: "Everything you see on Universalis is open for anyone to use" (tool's wording), with the API linked to the documentation. Game data is credited to XIVAPI and FFCafe; the page thanks karashiiro, goat, Vekien, Miu and Mino and all uploaders.
- `https://raw.githubusercontent.com/Universalis-FFXIV/Universalis/master/LICENSE`: MIT licence, copyright 2019 karashiiro. It covers the source code of the project, not the crowd-sourced market data, so it does not answer the terms question.
- The endpoint paths `/api/v2/{world}/{itemIds}` and `/history/` in `docs/08` are not contradicted by anything read; they were not confirmed against the live documentation either.
- GitHub issue 1165 of the Universalis repository (stored copy) confirms that an invalid world, data centre or region returns 404, while an invalid item identifier such as 0 returns 200 with empty fields. EXP-030 must therefore treat an all-empty record as "no data", not as an error.

## Point 3. Square Enix materials rule

- The `about` page carries "FINAL FANTASY XIV © 2010 - 2020 SQUARE ENIX CO., LTD. All Rights Reserved."
- Per `docs/08` section 4: Square Enix's materials licence limits commercial use of game art. Decision for the site: **no game icons or other Square Enix artwork are used; item images are omitted** on Final Fantasy XIV pages. Item names are plain text only.
- The Square Enix materials licence itself was not read in this task (not verified: not part of the task steps).

## Point 4. Attribution

Universalis publishes no required attribution wording that could be read. Proposed text for EXP-030 (configuration): `Prices from Universalis (crowd-sourced Final Fantasy XIV market board data)`, linked to `https://universalis.app/`. It must not imply endorsement by Universalis or Square Enix.

## Live check, 2026-12-22 (EXP-030)

Read at the source: `https://universalis.app/swagger/v2/swagger.json` (the documentation itself) and live answers. This replaces the conservative defaults above.

| Item | Result |
|---|---|
| Identifiers per call | at most 100, for `/api/v2/aggregated/` and `/api/v2/history/` ("Up to 100 item IDs can be comma-separated"). The connector asks for 50, because groups of 100 were answered with status 504 for the data centre Mana again and again, and groups of 20 to 50 were not |
| Preferred endpoint | the documentation strongly prefers `/aggregated/` when single offers are not needed, because it uses only cached values |
| `averageSalePrice`, `dailySaleVelocity` | from the sales of the last 4 days |
| History | at most 99,999 entries per item are documented; 9,999 came back in practice. Each entry holds the name of the buyer, which is never read or stored |
| Rate limit | still not stated in the documentation. One poll sends 6 requests at a time and at most 6 per second; about 85 seconds for one data centre, every two hours |
| Marketable items | 16,845 |
| Names and categories | XIVAPI v2, `https://v2.xivapi.com/api/sheet/Item`, 500 rows per page |
| Terms | none found; the about page still says that everything is open for anyone to use |

Square Enix's Materials Usage License (read as a copy on the Final Fantasy XIV Online Wiki) covers screenshots, video and artwork and does not allow commercial use of them. The site uses none. The trademark notice stands in `content/articles/how-we-measure-final-fantasy-xiv-prices.md`.
