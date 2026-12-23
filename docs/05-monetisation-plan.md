# 05 - Monetisation plan

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

Date: 2026-12-16. Binding source: `docs/01-decisions.md`. Research behind this plan: `docs/research/05-monetization.md`, `docs/research/03-data-and-legal.md` Part B, `docs/research/04-stack-and-hosting.md` section 7.

**Revision note (2026-12-16).** This document was revised after the evidence review (`docs/research/08-evidence-search.md`, `docs/research/09-evidence-demand-and-traffic-model.md`, `docs/research/10-evidence-product-and-revenue.md`; decisions EVD-1 to EVD-7). The assumption register and the validation experiments are in `docs/14-assumptions-evidence-and-validation.md`. Any figure marked "estimate" is a planning assumption, not a measurement. The revenue table of section 2.2 is conditional on traffic; section 2.2 states the months at which each traffic level is plausible under EVD-1, and all prices and tier contents are hypotheses to be tested before billing is built (MON-2).

How to read the status labels:

- **Verified**: confirmed on a primary source in the research.
- **Verify**: not confirmed on a primary source. The task or owner action that first depends on the figure must confirm it on the page named and record the result in its completion note. Until then, treat the figure as a planning value only.
- **Estimate**: a modelling assumption made by the planning thread.

Money is written in euro or United States dollars ("dollars"). Where a conversion is needed this plan uses 1 euro = 1.15 dollars (Estimate).

The monetisation workstream (code MON) owns `site/src/VirtualEconomyIndex.Web/Features/Advertising/`, `Features/Consent/`, `Features/Billing/` and `Features/Affiliates/`. Legal page text lives in `content/legal/` (workstream CNT). Every threshold, price, limit and switch named below is configuration (decision TECH-13).

---

## 1. Revenue strategy

### 1.1 The four revenue lines

| Line | What it is | When it is switched on | Trigger |
|---|---|---|---|
| A. Marketplace affiliate and featured-marketplace deals | Commission on outbound clicks to marketplaces; flat fee for a labelled "Featured marketplace" module | Click logging from the first release (Phase 1). Affiliate parameters as each programme is joined. Flat-fee offers from 100,000 monthly sessions | First marketplace page live |
| B. Subscriptions | Plus and Pro (decision MON-2) | Phase 3 (decisions MON-2 and EVD-3) | Accounts are live. Billing is built in phase 3 at the MON-2 prices; the pricing experiment is informational and may change MON-2 first, but does not gate the build (EVD-3). No account-count gate |
| C. Display advertising | Programmatic advertising in reserved slots (decision MON-4) | Phase 3 | The first cohorts are indexed (decision MON-4) and the consent platform is live (decision MON-6). There is no session threshold: MON-4 names none |
| D. Data products | Metered API, datasets, index licensing, reports, newsletter sponsorship | Free attributed API in Phase 3; paid plans when the first commercial enquiry arrives or at 250,000 monthly sessions | See section 8 |

### 1.2 Expected share by stage (base case of section 2)

| Monthly sessions | Advertising | Marketplace money (affiliate plus featured) | Subscriptions | Data products |
|---|---|---|---|---|
| 50,000 | 26% | 5% | 69% | 0% |
| 250,000 | 32% | 3% | 50% | 15% |
| 1,000,000 | 37% | 3% | 42% | 18% |
| 5,000,000 | 45% | 3% | 37% | 15% |

These shares follow the revised base case of section 2. Subscriptions and data products carry the business below one million sessions. Marketplace money is small in the base case because open affiliate programmes credit new accounts only and no featured-placement fee is counted before a written offer exists; it becomes a major line only if the click logs and written terms show it (estimated chance that it is 25 percent or more of revenue at 250,000 sessions: 35 to 55 percent). Advertising grows with scale, but search traffic and subscriptions depend on speed and trust, so when a task must trade advertising yield against page speed, trust or the upgrade path, advertising loses.

### 1.3 No gambling money (decision POS-5)

The site takes no money from gambling, case-opening or skin-betting sites: no advertising, no affiliate links, no sponsored content, no featured placement, no newsletter sponsorship, and no listing of such sites in marketplace comparison tables.

Reasons:

1. **Danish criminal law.** Advertising gambling that has no Danish licence is an offence under the Danish Gambling Act, and the regulator (Spillemyndigheden) treats affiliates as promoters. An individual was fined 100,000 Danish kroner in November 2023 for this (Verified in research). Verify the exact subsection with a lawyer before any exception is ever considered.
2. **Minors.** The audience starts at about 16 years old.
3. **Valve.** Valve's tournament licence (December 2025, binding on all tiers from July 2026) bars sponsors that rely on its game economies; it names case-opening sites and also skin trading sites, key resellers and companies that interact with player inventories (Verified in `docs/research/10-evidence-product-and-revenue.md` section 11). The same rule is a risk to the marketplaces this plan hopes to earn from (section 5).
4. **Advertising networks.** Networks restrict gambling content and classify the whole domain.
5. **Payments.** Merchant of record providers restrict gambling-related businesses (Verify in the provider's acceptable-use policy).
6. **Positioning.** A clean site is a selling point to press, brand advertisers and regulators (decisions POS-2, POS-3). No evidence was found that neutrality changes what users choose (estimated chance 15 to 30 percent), and incumbents take gambling money, so the forgone income is unknown and probably large; the estimated chance that the business covers its costs without it is 90 to 97 percent.

Categories to block in every advertising network console, on the day the account is opened and re-checked monthly:

| Block | Notes |
|---|---|
| Gambling and betting (all sub-categories, including "18+ only" and social casino games) | Sensitive category in AdSense |
| Case opening, case battles, skin betting, jackpot, coinflip, crash and roulette sites | Block by category and by advertiser URL list kept in `Advertising:BlockedAdvertiserDomains` |
| Cryptocurrency casinos and cryptocurrency trading with leverage | |
| Loot-box and "mystery box" shops | |
| Get-rich-quick, binary options, contracts for difference | |
| Game cheats, hacks, account sellers and boosting services | Protects standing with publishers |
| Adult content, dating, tobacco, vaping, alcohol, weapons | Audience includes minors |
| Key resellers with reputational problems (G2A) | Owner may relax later |

Editorial coverage of the gambling sector as data or news is allowed, with no outbound tracking links. Coverage of Valve's own in-game cases (odds, expected value) is information, not promotion.

---

## 2. Revenue model

### 2.1 Assumptions (all Estimate, from the research)

The assumptions were revised after `docs/research/10-evidence-product-and-revenue.md` (sections 8 to 10), which recommends planning between the earlier low case (3 to 5 dollars per thousand sessions) and the earlier base case (14 to 19) until the revenue experiments report. The revised base case below comes to 6 to 8 dollars per thousand sessions.

| Driver | Low | Base | High |
|---|---|---|---|
| Advertising revenue per thousand sessions, net, after ad-block, at 50,000 sessions (AdSense) | 1.00 dollars | 1.50 | 5.00 |
| Same at 250,000 sessions (NitroPay) | 1.50 | 2.50 | 7.00 |
| Same at 1,000,000 sessions | 2.00 | 3.00 | 9.00 |
| Same at 5,000,000 sessions (direct deals added) | 2.00 | 3.50 | 10.00 |
| Sessions with an outbound marketplace click (measured by the click log from Phase 1) | 3% | 8% | 12% |
| Clicks that earn anything | Only clicks that create a new account at the marketplace under open-programme terms; proposed test: pass at 5 percent of clicks credited, fail under 2 percent | | |
| Commission on a credited account | A share of the marketplace's fee, not of the sale: 20 percent of a fee of 2 to 10 percent is 0.4 to 2 percent of the trade | | |
| Resulting affiliate revenue per thousand sessions | 0.10 dollars | 0.27 | 3.84 |
| Featured-marketplace fees | 0 | 0 until a written offer exists | The earlier base values |
| Unique visitors | sessions divided by 2.5 | | |
| Paying share of unique visitors at 50,000 and 250,000 sessions | 0.05% | 0.15% | 0.30% |
| Paying share at 1,000,000 sessions | 0.05% | 0.13% | 0.27% |
| Paying share at 5,000,000 sessions | 0.04% | 0.11% | 0.22% |
| Net revenue per subscriber per month after payment fees and value added tax | 4.50 dollars | 6.50 | 9.00 |
| Sessions with no advertising revenue because of ad-block | 25% to 40% by national averages; plan on 40% or more for a young, male, desktop audience | | |

What changed and why:

- **Advertising: the base moves to the low half of the range.** No publisher-reported figure confirms 2 to 5 dollars per thousand sessions. The estimated chance of reaching that range is 45 to 60 percent at the NitroPay step and 25 to 40 percent at the AdSense step, where 1.00 to 2.50 dollars is more likely. Tool sites earn about 52 percent more per session than the network average, but blocking gambling and skin-site advertisers removes the buyers most interested in this audience. Low and high are unchanged.
- **Affiliate: income on new accounts only.** The earlier model assumed a 2 percent commission on the order for 3 percent of all outbound clicks. The programme terms that could be read (DMarket) pay only for users who register or first log in within 7 days of the click, exclude users who joined more than 180 days earlier, pay a share of the marketplace's fee into a marketplace balance, and can end without notice. Visitors to a comparison site mostly hold accounts already, so most clicks earn nothing. The base is therefore the earlier low case (0.27 dollars per thousand sessions) until two months of click logs exist; the earlier base (3.84) becomes the high case, with an estimated 10 to 25 percent chance; the low case (0.10) is an estimate. VAL-E16 in the validation document measures the share of clicks credited and the revenue per thousand sessions.
- **Featured-marketplace fees: not counted in the base case** until a marketplace has made a written offer. The rate card of section 5.4 is an estimate with no evidence behind it.
- **Subscription conversion: the base is halved.** The general benchmark (median download-to-paid conversion of 2.18 percent for freemium applications and 1.5 percent for low-priced products) supports 1 to 3 percent of registered users, but the niche evidence does not: the market leader gives unlimited alerts, portfolios and an inventory manager away and charges only for its data interface (about 120 and 240 dollars a month). The estimated chance that 1 to 3 percent of registered users pay for Plus as specified is 15 to 30 percent. The earlier base share becomes the high case. Retention after twelve months is about 17 percent on monthly plans and 44 percent on yearly plans, so subscribers need constant replacement.
- **Data products: unchanged.** A data tier is the only paid product with a proven price in this niche (estimated chance that a data tier at 24 euro or more finds 20 customers by 250,000 sessions: 35 to 55 percent).

Data-product income is a judgement entry. All gambling-adjacent income is excluded.

### 2.2 Expected monthly revenue in dollars

| Monthly sessions | Case | Advertising | Affiliate | Featured marketplace | Subscriptions (subscribers) | Data products | Total |
|---|---|---|---|---|---|---|---|
| 50,000 | Low | 50 | 5 | 0 | 45 (10) | 0 | about 100 |
| | Base | 75 | 14 | 0 | 195 (30) | 0 | about 280 |
| | High | 250 | 192 | 0 | 540 (60) | 100 | about 1,100 |
| 250,000 | Low | 375 | 25 | 0 | 225 (50) | 0 | about 630 |
| | Base | 625 | 68 | 0 | 975 (150) | 300 | about 2,000 |
| | High | 1,750 | 960 | 500 | 2,700 (300) | 1,000 | about 6,900 |
| 1,000,000 | Low | 2,000 | 100 | 0 | 900 (200) | 200 | about 3,200 |
| | Base | 3,000 | 270 | 0 | 3,380 (520) | 1,500 | about 8,200 |
| | High | 9,000 | 3,840 | 2,500 | 9,720 (1,080) | 5,000 | about 30,100 |
| 5,000,000 | Low | 10,000 | 500 | 0 | 3,600 (800) | 1,000 | about 15,100 |
| | Base | 17,500 | 1,350 | 0 | 14,300 (2,200) | 6,000 | about 39,200 |
| | High | 50,000 | 19,200 | 10,000 | 39,600 (4,400) | 20,000 | about 138,800 |

The revised base case is 6 to 8 dollars per thousand sessions in total; the low case is 2 to 3; the high case is 22 to 30. The earlier table (base 14 to 19) is withdrawn. The spread between low and high comes mostly from the share of outbound clicks that marketplaces credit and from subscription conversion, which are measured by the experiments in `docs/14-assumptions-evidence-and-validation.md` (pricing page with "Notify me" buttons, AdSense on one page type, click logs with two open programmes), not chosen by the plan.

**When each traffic level is plausible (EVD-1).** The table above is conditional on traffic. The planning forecast of monthly visits (treated here as sessions) is, as 10th percentile / median / 90th percentile: month 6: 1,800 / 7,000 / 19,900; month 12: 5,400 / 20,200 / 51,800; month 18: 12,700 / 46,600 / 112,900; month 24: 20,800 / 77,600 / 193,000. Interpolating between those points (estimate):

| Monthly sessions | 90th percentile path | Median path | 10th percentile path |
|---|---|---|---|
| 15,000 (former advertising trigger, removed: MON-4 has none) | about month 5 | about month 10 | about month 20 |
| 50,000 | about month 12 | about month 19 | not within 24 months |
| 250,000 | not within 24 months (193,000 at month 24) | not within 24 months | not within 24 months |
| 1,000,000 | outside the forecast; under 1 percent chance within three years for organic visits alone | outside the forecast | outside the forecast |
| 5,000,000 | outside any evidence: the largest neutral site in this market has about 1.9 million visits | outside any evidence | outside any evidence |

Expected monthly revenue in dollars at the forecast traffic, with every line switched on (estimate):

| Month | Revenue case | 10th percentile traffic | Median traffic | 90th percentile traffic |
|---|---|---|---|---|
| 12 | Low (about 2 dollars per thousand sessions) | about 10 | about 40 | about 100 |
| 12 | Base (about 6) | about 30 | about 115 | about 300 |
| 24 | Low (2 to 2.5) | about 40 | about 160 | about 460 |
| 24 | Base (6 to 7.5) | about 120 | about 470 | about 1,400 |

The rows for 250,000 sessions and above in the revenue table describe a site that the forecast does not reach within 24 months; they are kept for the rate cards and network steps that are triggered by traffic, not as an expectation.

### 2.3 Monthly costs

| Item | Cost per month | Status |
|---|---|---|
| Server (decision HOST-1, shared with the CS Arbitrage application) | 5 to 10 euro if the site has to create it; the totals below keep the earlier 24 euro as a conservative upper bound | Verify when ordering |
| simply.com domain and mailboxes | about 0.70 euro in year one, about 17.40 euro from year two | Verify |
| GitHub (repository and Actions) | 0 on the free tier. Cloudflare, error tracking and uptime monitoring are not used at launch; they are upgrades switched on only for a measured problem (decisions MIN-6, HOST-7) | Verify limits yearly |
| Consent management platform | 0 (section 4); only from phase 3, together with advertising, not needed before launch | Verify |
| Transactional email | 0 up to 3,000 emails per month, then about 20 dollars; only from phase 2, when email sign-in ships (decisions TECH-11, PROD-9) | Verify |
| Merchant of record fee | about 12 percent of a monthly Plus payment, about 7 percent of a yearly Plus payment (section 7) | Verify |
| Advertising network share | already deducted; all advertising figures are net | |
| Accountant (optional, owner decision) | 0 to 100 euro | Estimate |
| Keyword tool for the optional checkpoint A (decision EVD-4) | one payment of about 140 dollars, not monthly, only if the owner chooses to buy it | Verify the price |
| **Fixed total** | **about 25 euro in year one; about 60 euro (69 dollars) from year two with paid email** | |

### 2.4 Break-even

Subscriber revenue in the model is already net of payment fees and value added tax, so only fixed costs need covering.

- Fixed costs of 69 dollars per month are covered by 11 Plus subscribers at the base net of 6.50 dollars each. At the revised base conversion (0.15 percent of unique visitors) 11 subscribers need about 18,000 monthly sessions.
- With every line switched on, break-even on 69 dollars is about 12,000 monthly sessions in the revised base case (about 6 dollars per thousand sessions) and about 35,000 in the low case (about 2 dollars). The earlier figures of 5,000 and 23,000 rested on the withdrawn base case.
- Timing under EVD-1 (estimate): on the median traffic path the base case covers fixed costs at about month 10 to 12 and the low case at about month 15; on the 10th percentile path the base case covers them at about month 18 to 20 and the low case not within 24 months; on the 90th percentile path the base case covers them in phase 3.
- No line except click logging is live before Phase 3 (months 4 to 6), and on the median path costs are not covered before about month 10. The owner therefore carries about 25 euro per month for ten to twelve months (about 250 to 300 euro) plus the optional keyword tool, not the five months and 125 euro stated earlier. On the 10th percentile path the carry runs past month 18 (about 650 euro by then, at 60 euro per month from year two).
- The owner's time is not costed. For scale, income of about 4,000 euro per month needs about 550,000 monthly sessions in the revised base case and about 1,500,000 in the low case. Neither is inside the forecast: the 90th percentile at month 24 is 193,000 sessions. At month 24 the revised base case gives about 470 dollars a month on the median path and about 1,400 on the 90th percentile path (section 2.2). The plan does not produce a salary within two years unless traffic or revenue per session ends far above the evidence.

---

## 3. Advertising

### 3.1 Network ladder (decision MON-4)

| Step | Network | Entry requirement | Switch rule |
|---|---|---|---|
| 0 | None | | `Advertising:Network` is `None` from the first release until the step 1 trigger. |
| 1 | Google AdSense | No traffic minimum (Verify). Pays 68 percent of advertiser spend, monthly, 70 euro threshold (Verify) | Apply when the first cohorts are indexed (MON-4). Enable only after section 4 is live in production. |
| 2 | NitroPay | 100,000 monthly page views; smaller sites by manual approval (Verified on Nitro's blog). Paid 7 days after month end (Verified). Revenue share about 80 percent (Verify: ask in writing) | Apply in the first month that reaches 100,000 page views. Switch when approved. Keep AdSense configuration for rollback. |
| 3 | Split test: NitroPay against Playwire and Venatus | Playwire: 500,000 monthly page views for managed service, paid 60 days after month end (Verified). Venatus: 1,500,000 monthly page views with 20 percent from high-value countries, paid 90 days after month end (Verified through Nitro's blog; Verify with Venatus) | Start at 500,000 page views with Playwire; add Venatus at 1,500,000. Run each challenger for 30 days on a 50 percent traffic split. Keep the network with the highest revenue per thousand sessions, provided Core Web Vitals do not degrade by more than 10 percent. Ask each for its revenue share and a minimum guarantee in writing first. |
| 4 | Direct sponsorship as house line items | From 1,000,000 monthly sessions | Sold by the owner; rules of section 5.4 apply. |

Timing under EVD-1 (estimate): step 1 starts when the first cohorts are indexed (MON-4), with no session threshold. Step 2 depends on pages per visit, which is not yet measured: at 3 pages per visit 100,000 page views is about 33,000 sessions, about month 15 on the median path. Steps 3 and 4 lie beyond month 24 on the median path. Plan on 1.00 to 2.50 dollars per thousand sessions at step 1.

Not used: Ezoic (heavy script; entry threshold unclear, Verify), Mediavine and Raptive (content and geography rules do not fit), Monumetric.

### 3.2 Slot specification

Every slot is one Razor partial, `_AdvertisingSlot`, taking a slot name. Templates include the partial from the first release.

Slot names, sizes, reserved heights and positions are those of `docs/09-interface-design-system.md` section 3.5, which wins on any difference; this table adds loading and refresh behaviour.

| Slot name | Desktop sizes | Mobile sizes | Reserved height | Position | Lazy load | Refresh |
|---|---|---|---|---|---|---|
| `Leaderboard` | 970x90 at 1280 px and above, 728x90 from 768 px | 320x100 | 90 px desktop, 100 px mobile | Between the header and the page; never between a page title and its headline value | No; requested after first paint | No |
| `InContent` (first) | 300x250 | 300x250 | 250 px | Between two page sections, after the first full section of content | Yes | No |
| `InContent` (second) | 300x250 | 300x250 | 250 px | After the third full section; only if the page has at least five sections | Yes | No |
| `Rail` | 300x600 | not rendered | 600 px | Right column, sticky, only at viewport width 1280 px and above | Yes | Yes |
| `AfterContent` | 728x90 | 300x250 | 90 px desktop, 250 px mobile | After the last content section, before the footer | Yes | No |
| `Anchor` | not rendered | 320x50 | 50 px; overlay, so no layout space | Fixed to the bottom of the viewport on mobile, with a visible close button | No | Yes |
| `FloatingVideo` | network default | not rendered | overlay | Desktop only, muted, closable. Off by default; test only from step 2; needs a design-system slot before it is built | Yes | Network controlled |

Rules for every slot:

- **Reserved height (decision MON-7).** A slot is rendered by the server only when it is enabled in configuration for that page type; a disabled slot renders nothing and takes no space. An enabled slot has a fixed width and height per breakpoint and never collapses: when no network fills it (including while `Advertising:Network` is `None`) it shows the house promotion, which is the static notice of section 3.5. Target cumulative layout shift below 0.1. No slot is enabled before Phase 3.
- **Lazy load.** Slots marked "Yes" request an advertisement when the container is within one viewport height of the visible area (an `IntersectionObserver` with a root margin of 100 percent). The advertising script itself loads after first paint with `async`, and only after the consent state is known.
- **Refresh.** Only `Rail` and `Anchor` refresh; only while the slot is at least 50 percent in view and the tab is active; minimum interval 30 seconds; at most 5 refreshes per page view; declared to the network. Verify the declaration requirement in each network's policy.
- **Density limits.** Mobile: at most three in-page slots plus the anchor, and the total advertising height may not exceed 30 percent of the main content height (Coalition for Better Ads standard, Verify current text). Desktop: at most four in-page slots plus the anchor. A page with fewer than three content sections carries `Leaderboard` and `Anchor` only. The anchor never covers more than 30 percent of the viewport height.
- **Script weight.** Advertising script is outside the budget of decision TECH-6 but must keep Largest Contentful Paint below 2.5 seconds and Interaction to Next Paint below 200 milliseconds at the 75th percentile.

### 3.3 Slots per page type

| Page type | Leaderboard | InContent (first) | InContent (second) | Rail | AfterContent | Anchor (mobile only) |
|---|---|---|---|---|---|---|
| Home, game hub | no | yes | no | no | yes | no |
| Item list, movers | no | no | no | yes | yes | no |
| Item, variant, case, collection | no | yes | yes | yes | yes | no |
| Marketplace profile, marketplace comparison | no | yes | no | yes | yes | no |
| Index, statistics | no | yes | no | yes | yes | no |
| Tool (calculator) | no | no | no | yes | yes | no |
| Article, glossary, methodology, release page | no | yes | yes | yes | yes | no |
| Search results | no | no | no | no | no | no |

Changed 2026-12-23: no `Leaderboard`, because every page, articles included, opens with a price or its subject, and no `Anchor`, because [Google allows an advertisement that stays in view on desktop only](https://support.google.com/adsense/answer/10734935). Both are settings in `Web.Advertising.json`; another network may allow the `Anchor`. None on search results either: the address holds what the visitor typed, and an advertisement would pass it on.

Advertising is forbidden (decision MON-4 plus this plan):

- On `/account/`, `/pricing/`, `/legal/`, checkout and checkout-return pages, `/about/`, `/press/`, `/contact/`, error pages, pages with index state `Hidden`, embeddable widgets and API documentation.
- Inside any table: never between the header and the rows, never between rows.
- Inside or overlapping a chart, a calculator form or a calculator result.
- Above a calculator on mobile; on tool pages the mobile anchor is also off because the visitor is typing.
- Styled to resemble a price row, a marketplace row or a navigation element.
- As a pop-up, interstitial, countdown page or sound-on video anywhere.

### 3.4 Configuration

Advertising is switched by configuration only; no template changes are needed to change network or slots.

| Key | Values | Default |
|---|---|---|
| `Advertising:Enabled` | `true` or `false`; master switch (`docs/06-architecture.md` section 8) | `false` |
| `Advertising:Network` | `None`, `AdSense`, `NitroPay`, `Playwire`, `Venatus`; with `None` every enabled slot shows the house promotion | `None` |
| `Advertising:Slots:{SlotName}:Enabled` | `true` or `false` | `false` |
| `Advertising:SplitTest:ChallengerNetwork`, `Advertising:SplitTest:ChallengerSharePercent` | network name; 0 to 50 | `None`; 0 |
| `Advertising:PageTypes:{PageType}:{SlotName}:Desktop` and `:Mobile` | `true` or `false` | the table in section 3.3 |
| `Advertising:Slots:{SlotName}:Sizes`, `:ReservedHeight`, `:Refresh` | per breakpoint | section 3.2 |
| `Advertising:Networks:{Network}:PublisherIdentifier`, `:ScriptUrl` | from the network | empty |
| `Advertising:ServeWithoutConsent` | `true` or `false` | `false` |
| `Advertising:BlockedAdvertiserDomains` | list | section 1.3 |
| `Advertising:AdsTxt:Mode`, `:Lines`, `:RedirectUrl` | `Placeholder`, `Inline`, `Redirect` | `Placeholder` |

Each network is one class implementing `IAdvertisingNetwork` (head script, slot markup, consent hook), registered by the feature folder (decision REPO-3). Split-test assignment is by a first-party session value, not a cookie that outlives the session.

**Per tier.** Public HTML is byte-identical for every visitor and is cached by the in-process output cache (decision HOST-2); the session cookie is scoped to `/account` and is never sent with public page requests, so the server cannot vary slot markup by tier. Instead `account-state.js` reads `showAdvertising` from `/account/state.json` (`docs/06-architecture.md` section 3.6): for a visitor with `AdvertisingFree` (Plus, Pro and all metered plans) it removes the slot containers and never loads the advertising script.

**ads.txt.** `/ads.txt` is served by the Advertising feature. In `Placeholder` mode it returns the standard record meaning "no authorised sellers" (`placeholder.example.com, placeholder, DIRECT, placeholder`; Verify against the current ads.txt specification) plus `OWNERDOMAIN=virtualeconomyindex.com`. In `Inline` mode it returns the configured lines (AdSense supplies one line). In `Redirect` mode it answers with status 301 to the network's hosted file, as NitroPay and Playwire sites do (Verified on comparable sites). Response is plain text, cached for one hour.

### 3.5 Ad-block handling

No wall, no detection pop-up, no blocked content. Each slot container holds a static, server-rendered notice that an advertisement covers when it loads:

> Advertising keeps the index free. Plus removes all advertising and unlocks full price history. [See Plus]

If the advertising script is blocked, the notice simply remains visible. It is one line of text with one link to `/pricing/`, in muted colours, with no animation. At the NitroPay step, enable the network's Acceptable Ads recovery (Verify terms) and measure it for 30 days; keep it only if complaints do not rise.

### 3.6 Measurement

| Measure | Source | Rule |
|---|---|---|
| Revenue per thousand sessions by country, device and page type | Network report joined to the first-party page-view counter (decision HOST-7), monthly. The counter records page views, not sessions, so until a session figure exists the measure is read per thousand page views | The switch rule in section 3.1 uses this figure. |
| Core Web Vitals before and after each change | Search Console Core Web Vitals report, plus a 14-day before and after comparison from real-user data | If the share of "good" URLs falls by more than 10 percentage points, or cumulative layout shift exceeds 0.1, revert the change within one week. |
| Viewability per slot | Network report | Remove a slot below 40 percent for a month. |
| Sessions with blocked advertising, and upgrade clicks from slot notices | First-party events, no cookies | Informs the Plus prompt wording. |

---

## 4. Consent and privacy plumbing (decision MON-6)

### 4.1 Platform choice

**Choice: Google's own Privacy and messaging tool** (inside the AdSense account). It is free, certified by Google, integrated with the Interactive Advertising Bureau Transparency and Consent Framework, and sets Consent Mode version 2 signals for Google tags without extra code. Verify at the AdSense application: (a) that it is still free and certified; (b) which Transparency and Consent Framework version Google requires; (c) that the first layer can show a "Do not consent" button of equal prominence, which Danish rules require; (d) that it exposes the standard `__tcfapi` interface so non-Google tags can read the choice.

**Fallback: CookieYes** on its free or lowest paid tier (Verify certification, page-view cap and price). Use the fallback if any of points (c) or (d) fails, or when a later network requires its own platform. NitroPay may bundle a consent platform (Verify); if it does, switch to it at step 2.

The site wraps the platform behind `Consent:Provider` (`None`, `GooglePrivacyAndMessaging`, `CookieYes`, `NetworkProvided`) so the swap is configuration. While `Advertising:Network` is `None` and Google Analytics is off, `Consent:Provider` is `None` and no banner is shown, because the site then sets only strictly necessary cookies and counts page views on the server with its own first-party page-view counter, which uses no cookies and no third-party script (decision HOST-7). The consent platform is not needed before launch; it arrives in phase 3 with advertising.

**Until then (decision MON-6, 2026-12-22):** the site's own cookie choice (`Components/ConsentBannerContainer/`, `consent.js`, `Web.Consent.json`) asks every visitor in every region about Google Analytics only. Google's requirement for a certified platform covers AdSense, Ad Manager and AdMob ([publisher requirements](https://support.google.com/adsense/answer/13554116), read 2026-12-22). The certified platform replaces it when advertising starts; tasks MON-013 and MON-020 then extend `consent.js` and `google-analytics.js`.

### 4.2 Consent Mode version 2 signal mapping

An inline script in the page head sets the defaults before any Google tag loads.

| Visitor choice | `ad_storage` | `ad_user_data` | `ad_personalization` | `analytics_storage` |
|---|---|---|---|---|
| Default in regulated regions, and after "Do not consent" | denied | denied | denied | denied |
| Accept all | granted | granted | granted | granted |
| Statistics only | denied | denied | denied | granted |
| Advertising without personalisation | granted | granted | denied | as chosen |
| Default outside regulated regions | granted | granted | granted | granted |

`functionality_storage` and `security_storage` are always granted (strictly necessary). The mapping from Transparency and Consent Framework purposes to these signals is done by the platform (Verify in its documentation).

### 4.3 What loads when

| Moment | Loads |
|---|---|
| Always, before consent | First-party HTML, CSS and script; the first-party page-view counter (on the server, no cookies); the consent platform script; the Consent Mode default stub; strictly necessary first-party cookies |
| Only after consent for advertising | The advertising network script and its slots |
| Only after consent for statistics | Google Analytics |
| After refusal in a regulated region | No advertising script and no Google Analytics while `Advertising:ServeWithoutConsent` is `false`. The slot notice of section 3.5 shows instead. The owner may set it to `true` to serve Google "limited ads" after confirming with the consent rules of the Danish Cookie Order (Verify) |
| Never, on any page | Social network pixels, session-replay tools, fingerprinting scripts, any third-party script on `/account/`, `/pricing/`, checkout pages and `/legal/` other than the consent platform and, after consent, Google Analytics (owner, 2026-12-22: every page a visitor can open; not `/owner/`, because its address carries the owner key) |

Consent is re-requested after 12 months or when the vendor list changes. A "Cookie settings" link in the footer of every page reopens the dialog. Personalised advertising is never enabled for an account that has declared an age under 18.

### 4.4 Regional behaviour

| Region | Detection | Behaviour |
|---|---|---|
| European Economic Area, United Kingdom, Switzerland | The platform's own location detection; the Consent Mode default uses the `region` parameter with the country codes of these regions (list in `Consent:RegulatedRegions`) | Banner on first visit; all four signals denied until a choice is made; refuse and accept are equally prominent; no pre-ticked boxes |
| United States | Platform's state-regulation message | No banner; footer link "Do not sell or share my personal information" where state law requires it (Verify) |
| Rest of world | | No banner; signals granted; "Cookie settings" footer link still works |
| Unknown location | | Treated as regulated |

### 4.5 Cookie list

Names of first-party cookies are set by the foundation and account tasks; if they differ, the register follows the code.

| Cookie | Set by | Purpose | Category | Lifetime |
|---|---|---|---|---|
| `__Secure-virtualeconomyindex-session` | Site | Sign-in session (ASP.NET Core Identity); scoped to `/account` (decision HOST-2) | Necessary | 30 days sliding |
| Anti-forgery cookie (name set by the accounts task; no abbreviation, decision TECH-14) | Site | Form protection | Necessary | Session |
| `display-currency` | Site | Display currency (decision URL-3) | Necessary (set at the visitor's request) | 12 months |
| `theme`, `change-palette` | Site | Dark or light theme; blue and orange change colours | Necessary (set at the visitor's request) | 12 months |
| `__cf_bm` | Cloudflare | Bot protection, only if Cloudflare is added later as an upgrade (decision MIN-6); not set at launch | Necessary | 30 minutes |
| `FCCDCF`, `FCNEC` | Google consent platform | Stores the consent choice (Verify names) | Necessary | 13 months |
| `__gads`, `__gpi`, `__eoi` | Google advertising on our domain | Advertising delivery and frequency capping (Verify names) | Advertising | 13 months |
| `IDE`, `test_cookie` | doubleclick.net | Advertising | Advertising | 13 months |
| `_ga`, `_ga_{identifier}` | Google Analytics | Statistics | Statistics | 13 months |
| Network cookies | NitroPay, Playwire, Venatus and their vendors | Advertising | Advertising | Listed from the platform's vendor list |
| Checkout cookies | Merchant of record, on its own domain | Payment and fraud prevention | Necessary | Provider's list |

### 4.6 Where the policy pages come from

- `/legal/privacy/` and `/legal/cookies/` are Markdown files in `content/legal/`, written in plain English by the content workstream from the checklist in research report 03 section B.4 (controller identity, purposes, legal bases, vendors, retention, transfers, rights, complaint to Datatilsynet).
- The cookie table on `/legal/cookies/` is rendered from one register file, `content/legal/cookie-register.json`. A task that adds a cookie edits the register in the same pull request.
- The owner approves both pages before Phase 3; a review by a Danish lawyer is optional. Both pages show their last-changed date and are linked from the footer and the consent dialog.

---

## 5. Affiliate and marketplace partnerships

### 5.1 Programmes

Rates are background knowledge from the research unless marked otherwise. Verify every row on the programme's own terms page before joining; the terms are recorded in the `Marketplaces:<Name>` configuration and in the owner's contract folder.

| Programme | Model | How to join | Status |
|---|---|---|---|
| Skinport | No open programme; direct partner deal | Email partnerships | Verify |
| CSFloat | No public programme; 2 percent seller fee leaves little to share | Direct contact | Verify |
| DMarket | 20 percent of DMarket's fee, not of the sale. The user must register or log in within 7 days of the click; users who joined more than 180 days earlier do not count. Paid only into a DMarket balance, 10-dollar minimum, unclaimed earnings expire after 365 days; DMarket may end the programme without notice | Public sign-up page exists (Verified) | Terms read in `docs/research/10-evidence-product-and-revenue.md` section 10; re-read before joining |
| Tradeit.gg | Share of trade commission, advertised up to about 35 percent of the fee | Dashboard sign-up | Verify |
| SkinBaron | Partner programme by application | Direct | Verify |
| Skinbid, BitSkins, Waxpeer, White.market, Skins.cash | Referral code, share of fee | In-account | Verify |
| CS.MONEY | Bespoke terms for larger sites | Direct | Verify |
| GamerPay (Copenhagen) | Referral or partner deal | Direct, in person if possible | Verify |
| Eneba, Kinguin | About 5 percent of sale, about 30-day cookie | Public programme | Verify |
| Humble, Fanatical, Green Man Gaming | About 5 percent on new customers, 30-day cookie | Impact network | Verify |
| Amazon Associates | 1 to 2.5 percent on games and hardware, 24-hour cookie | Open sign-up per country | Verify |
| eBay Partner Network, TCGplayer | 1 to 5 percent; needed only if trading cards are scaled after gate B (the pilot of decision POS-6 carries no affiliate links) | Open sign-up; Impact | Verify |
| G2A | Not joined | | Reputational risk |

Open programmes pay little; direct deals pay. On a credited trade expect 0.4 to 2 percent of traded value (a 20 percent share of a fee of 2 to 10 percent; Estimate), and expect most clicks not to be credited at all, because open programmes pay on new accounts only (section 2.1). The owner asks three marketplaces for written terms and joins two open programmes; 60 days and about 2,000 logged clicks then show the share credited and the revenue per thousand sessions (proposed pass: 5 percent credited and 1 dollar per thousand sessions; fail: under 2 percent or under 0.25 dollars; binding thresholds in `docs/14-assumptions-evidence-and-validation.md`). Two further risks: Valve's tournament licence now treats skin trading sites like case-opening sites as sponsors, and Valve is pulling trading activity back to Steam, which threatens the marketplaces themselves.

### 5.2 Link format rules

1. **Every** outbound link to a marketplace goes through `GET /go/{marketplace}/`, whether or not an affiliate deal exists, so all clicks are measured. Optional query parameters: `item` (item slug), `variant` (variant slug), `placement` (one of `ComparisonTable`, `ItemSummary`, `MarketplaceProfile`, `FeaturedModule`, `Newsletter`, `Tool`).
2. The endpoint looks up the marketplace by slug and builds the destination from `Marketplaces:<Name>:ListingUrlTemplate`, the stored listing URL or the `Marketplaces:<Name>:AffiliateUrlTemplate` configuration value. It never redirects to a URL taken from the request. Unknown marketplace or item returns status 404.
3. Response: status 302, `Cache-Control: no-store`, `X-Robots-Tag: noindex, nofollow`. `/go/` is disallowed in `robots.txt`.
4. Click log (`affiliate_clicks` table, `docs/07-data-model.md` section 2.6): time in Coordinated Universal Time, marketplace, variant, page type, placement, whether the link carried affiliate parameters. No user identifier is stored (the session cookie is not sent to `/go/`, decision HOST-2) and no cookie is set. Requests from known crawlers are not logged.
5. Link markup when an affiliate or paid relationship exists: `rel="sponsored nofollow noopener"` and a visible label at the link (decision MON-5). When none exists: `rel="nofollow noopener"` and no label.
6. The visible label is the text "Affiliate" in a small badge beside the link or as a column note in the table header ("Links marked Affiliate may earn us a commission"). On a Danish-language page the label is "Reklame".
7. **Ordering.** The comparison table sorts by total price to the buyer unless the visitor sorts otherwise. No affiliate status, fee or contract may enter the sort key, the tie-break, the default filter, the row highlight or the "lowest price" badge. Ties break by most recent observation time. A unit test asserts that the sort is identical with every marketplace's affiliate flag flipped.
8. Affiliate parameters are off per marketplace with `Marketplaces:<Name>:AffiliateEnabled`.

### 5.3 Disclosure text

On every page with a labelled link, directly above the comparison table:

> Prices are sorted from lowest to highest. Links marked "Affiliate" may earn us a commission at no cost to you. Commissions never change the order of this table. [How we make money]

On `/legal/affiliate-disclosure/` (titled "How we make money"):

> virtualeconomyindex.com is free to use and is paid for by advertising, commissions from marketplaces, subscriptions and data licences.
>
> **Marketplace links.** Some links to marketplaces are affiliate links, marked "Affiliate". If you buy or sell after following one, the marketplace may pay us a commission. You pay nothing extra. The marketplaces that pay us are listed below.
>
> **Ranking.** Comparison tables are sorted by the total price to the buyer, including known fees, unless you choose another sort. Payment never changes a marketplace's position, price, rating or review.
>
> **Featured marketplaces.** A marketplace can pay for a module labelled "Featured marketplace - Sponsored". It sits outside the comparison table.
>
> **What we refuse.** We take no money from gambling, case-opening or skin-betting sites, and we do not list them.
>
> **Advertising.** Free pages show advertising. Subscribers see none.

The list of paying marketplaces on that page is rendered from the marketplaces with `AffiliateEnabled` set, never hand-edited.

### 5.4 The featured-marketplace offer

**What is sold**

- A "Featured marketplace" module on item, case and collection pages, placed below the comparison table (never inside it), showing the partner's logo, one line of copy, its live price for the item and a link through `/go/`.
- A "Featured partners" strip at the top of `/marketplaces/`.
- One labelled mention per month in the newsletter, once the newsletter exists.
- Display of a partner discount code on the partner's own marketplace profile page.
- At most three featured partners at a time, rotated with equal share.

**What is never sold**

- Position, highlight or badge inside any comparison table (decision MON-5).
- Ratings, review text, fee data or any figure on a marketplace profile.
- Index membership, weights or methodology.
- Removal or demotion of a competitor.
- Editorial coverage, "best marketplace" awards, or unlabelled links.
- Raw visitor data.
- Anything to a gambling, case-opening or skin-betting operator (decision POS-5).

**Label.** Every featured module carries the text "Featured marketplace - Sponsored" above the logo, in the same size as body text, and its link uses `rel="sponsored nofollow noopener"`.

**Starting rate card** (Estimate; validate by asking two marketplaces for their standard offer; no featured-marketplace income is counted in the base case of section 2 until a written offer exists; under EVD-1 the 100,000-session row is not reached before about month 17 even on the 90th percentile path, and not within 24 months on the median path)

| Monthly sessions | Flat fee per partner per month | Plus |
|---|---|---|
| Below 100,000 | 0 euro: "founding partner" offer, free for three months in return for written display permission (decision DATA-6) and affiliate terms | Revenue share only |
| 100,000 to 250,000 | 300 euro | Revenue share |
| 250,000 to 500,000 | 500 euro | Revenue share |
| 500,000 to 1,000,000 | 1,000 euro | Revenue share |
| 1,000,000 to 2,500,000 | 2,000 euro | Revenue share |
| 2,500,000 to 5,000,000 | 4,000 euro | Revenue share |
| Above 5,000,000 | 7,500 euro, negotiated | Revenue share |

Contracts are for three months, renewable, invoiced in advance. Before the first paid contract the owner decides the company form (section 9).

**Outreach email template**

> Subject: Listing [Marketplace] on virtualeconomyindex.com - permission and partnership
>
> Hello [name],
>
> I run virtualeconomyindex.com, a neutral price index for Counter-Strike 2 items. We compare prices across marketplaces and send buyers to the best price. We sell nothing ourselves and take no gambling money.
>
> 1. May we display your prices using [your public API] within your published limits, with a link to you on every row? I would like your written confirmation.
> 2. Do you have an affiliate or partner programme? We log every outbound click, so I can report how many buyers we send you. [After launch: last month we sent you [number] clicks.]
>
> We also offer a clearly labelled "Featured marketplace" module outside the price table, free for three months for marketplaces that confirm both points. Ranking in the table is by price only and cannot be bought.
>
> Best regards,
> [name], virtualeconomyindex.com, [city], Denmark

### 5.5 Pipeline: whom to contact first

1. **GamerPay** - Copenhagen-based; ask for a meeting; target as the first founding partner.
2. **Skinport** - European operator with database rights, so written permission matters most.
3. **SkinBaron** - German operator; same reason.
4. **CSFloat** - largest tool-minded audience; permission first, money unlikely.
5. **DMarket** - public programme; join directly.
6. **Tradeit.gg** - public programme; join directly.
7. **CS.MONEY** - direct deal once traffic passes 100,000 sessions.
8. **BitSkins, Waxpeer, Skinbid, White.market, Skins.cash** - join in-account programmes as each connector goes live.
9. **Eneba, Kinguin, Humble, Fanatical, Green Man Gaming** - only when game-key pages exist.

---

## 6. Subscriptions

Subscriptions are conditional (decisions MON-2, EVD-3, EVD-6). All prices and the split of features between tiers are hypotheses: comparable data access sells for 120 to 240 dollars a month elsewhere, so Pro may be underpriced and Plus may be too weak, and a competitor gives alerts and portfolios away without limit. Alongside the billing tasks (it does not block them, EVD-3), the pricing experiment (VAL-E11 in `docs/14-assumptions-evidence-and-validation.md`, which owns its design and thresholds) runs on a test version of `/pricing/` with "Notify me" buttons instead of checkout. Price pairs rotate by calendar week, nobody is charged, and the page says that the plans are not yet available and that the price shown is being tested. Pass: 4 percent of pricing-page views click Plus, or 5 Pro enquiries; fail: under 1.5 percent and no enquiry. The result informs the owner, who may update MON-2 before billing ships; billing is built in phase 3 either way (EVD-3).

### 6.1 Tier definitions (decisions MON-1, MON-2)

| | Free | Plus | Pro |
|---|---|---|---|
| Monthly price | 0 | 5.99 euro or 6.99 dollars | 24 euro or 29 dollars |
| Yearly price | | 49 euro or 59 dollars | 228 euro or 279 dollars |
| Advertising | Shown | None | None |
| Current prices, tools, indexes | All | All | All |
| Price history | Up to a year in graphs | Full | Full |
| Alerts | 50, on every channel | 500 | 5,000 |
| Watchlists | 1 with 200 entries | 10 with 500 entries each | As Plus |
| Portfolios | 3 | Unlimited | Unlimited |
| Index daily closes as CSV, embeds, monthly open dataset (decision PROD-6) | Free with attribution | Free with attribution | Free with attribution |
| CSV export (item history, portfolio) | No | Yes, 10 exports per day | Yes, 100 per day |
| Bulk export | No | No | Yes |
| API | Free attributed tier (section 8) | Free attributed tier | Commercial use, 5,000 requests per day |
| Webhooks | No | No | Yes |

Pro includes everything in Plus. Currency shown: euro to visitors in the European Economic Area, dollars elsewhere; prices to consumers in the European Union are shown including value added tax (Verify that the provider supports tax-inclusive prices in two currencies).

- **Trial.** No free trial and no card-on-file trial, because card trials drive disputes in a young audience. The 90-day free history is the trial.
- **Refund.** A full refund on request within 14 days of the first payment of any plan, once per customer, no questions asked. Renewals are refunded within 14 days only if the plan was not used after renewal. The owner issues refunds in the provider's dashboard on the first complaint.
- **Student pricing.** None.
- **Regional pricing.** None at launch. Revisit in Phase 4 together with the first translated language, if the German test passes: about 40 percent lower for Brazil, Turkey and Poland through the provider's per-country prices (Verify support).
- **Price changes.** Existing subscribers keep their price for 12 months after any increase.

### 6.2 Entitlement model

Features never check a tier name. They ask `IEntitlementService` for a named entitlement or a limit. Tiers map to entitlements in configuration (`Plans:<PlanName>:*`); the code contract is the `Entitlements` record of `docs/06-architecture.md` section 7, and the names in the table below describe its fields and limits.

| Entitlement | Free | Plus | Pro | Metered plans | Enforced by |
|---|---|---|---|---|---|
| `HistoryDays90` | yes | | | | History queries clamp the start date on the server; chart ranges beyond the limit are not sent to the client |
| `FullHistory` | | yes | yes | yes | Same check, no clamp |
| `AdvertisingFree` | | yes | yes | yes | `account-state.js` removes the slot containers; no advertising script (section 3.4) |
| `AlertLimit5` / `AlertLimit50` / `AlertLimit500` | 50 | 500 | 5,000 | 5,000 | Count check when creating an alert |
| `PortfolioLimit1` / `PortfolioUnlimited` | 3 | unlimited | unlimited | unlimited | Count check when creating a portfolio |
| `CsvExport` | | 10 per day | 100 per day | 100 per day | Export endpoint; daily counter per user |
| `BulkExport` | | | yes | yes | Bulk export endpoint |
| `ApiFreeAttributed` | yes | yes | | | API key rate limiter |
| `ApiCommercial` | | | yes | yes | API key rate limiter; daily request limit and history depth from the plan (section 8) |
| `Webhooks` | | | yes | yes | Webhook registration endpoint |

The entitlement names `AlertLimit5`, `AlertLimit50`, `AlertLimit500` and `PortfolioLimit1` are identifiers fixed in `docs/06-architecture.md` section 7 and are not renamed here; the numbers inside the names are historical. The limits that apply are the values in this table (decisions MON-1 and MON-2: 50, 500 and 5,000 alerts; three portfolios on Free), held in configuration (decision TECH-13). The index daily-close CSV needs no entitlement (decision PROD-6); `CsvExport` covers item-history and portfolio exports.

Rules:

- The highest limit among a user's entitlements applies.
- On downgrade nothing is deleted. Alerts and portfolios above the new limit are paused, newest first, and marked "Paused - upgrade or remove others to resume".
- The `entitlements` table allows manual grants (`source_name` `Manual` or `Promotion`) with an expiry date `valid_until_utc` (press, partners, academics, compensation).
- Entitlements are read from the local `entitlements` and `subscriptions` rows, never from the payment provider at request time.

### 6.3 Pricing page (`/pricing/`)

From Phase 1 a test version of this page carries the pricing experiment: the same sections, with "Notify me" buttons that record the plan and price shown instead of opening a checkout, and a plain statement that paid plans are not yet on sale. Checkout buttons replace them in Phase 3 at the tested prices.

Sections in order:

1. Heading "Free forever. Plus when you want more." and one sentence: all prices, tools and indexes are free.
2. Monthly or yearly toggle (a plain link pair that works without JavaScript); yearly shown first with "two months free".
3. Three plan cards: Free, Plus (marked "Most popular"), Pro, each with price, five bullet points and one button.
4. Comparison table: the table of section 6.1.
5. "For developers and businesses": the metered API plans of section 8 with a link to the API documentation.
6. Trust row: "Cancel in two clicks", "14-day refund", "Secure checkout by [provider], who is the seller of record and handles tax".
7. Questions and answers (plain HTML, no `FAQPage` markup per decision SEO-4): what stays free; why we charge (links to "How we make money"); how to cancel; refunds; payment methods; whether value added tax is included; pausing; what happens to alerts and portfolios on downgrade; commercial use of data; why there are no student or regional discounts; who the seller on the receipt is.

The page carries no advertising and is `index, follow`.

### 6.4 Upgrade prompt placements

| Placement | Trigger | Form |
|---|---|---|
| Chart range selector | Visitor selects a range beyond a year | Inline panel in place of the missing range; the chart of the year stays visible |
| Alert creation | Fifty-first alert | Inline message in the form |
| Portfolio creation | Fourth portfolio | Inline message |
| Export button | Free user clicks an item-history or portfolio CSV export (the index daily-close CSV is free, decision PROD-6) | Inline message |
| Advertising slot notice | Section 3.5 | One line of text |
| Account page | Always for free users | Plan card |
| API documentation | Commercial use section | Link to Pro |
| Alert emails | Footer of every fifth alert email | One line |

Never: a modal on arrival, a prompt that hides free content, more than one prompt in view at a time, countdown timers, or false scarcity.

### 6.5 Expected conversion

- General benchmark: subscription applications convert a median of 2.18 percent of downloads to paid by day 35 on freemium plans and 1.5 percent for low-priced products (RevenueCat, about 75,000 applications; applications, not websites). For a site whose traffic is mostly anonymous search visits that is roughly 0.1 to 0.5 percent of monthly unique visitors (background knowledge in research report 05 section 5; Verify against the site's own data after 90 days).
- Niche evidence: the market leader's consumer plan is free (unlimited alerts, portfolios, inventory manager, 1,000 interface calls a month); it charges only for data access, at 119.90 and 239.90 dollars a month. Estimated chance that 1 to 3 percent of registered users pay for Plus as specified: 15 to 30 percent.
- Retention: about 17 percent of monthly subscribers and 44 percent of yearly subscribers remain after twelve months (same source).
- Yearly plans take 30 to 50 percent of sign-ups when discounted by about two months (research report 05; Verify).
- Planning values (Estimate): 0.15 percent of unique visitors paying at 250,000 sessions (0.05 to 0.30 percent); 40 percent of new subscribers on yearly. These are replaced by the result of the pricing experiment.
- Price benchmarks (Verify on each pricing page): GE Tracker, backpack.tf and PriceCharting charge about 4 to 6 dollars per month; API vendors 10 to 300; the market leader's data plans 120 to 240. Pro at 24 euro with 5,000 commercial requests a day gives far more than the leader's 120-dollar plan (10,000 calls a month) and is probably underpriced.

### 6.6 Churn reduction

- **Yearly plan first.** Yearly is the preselected option. It also halves the payment fee percentage.
- **Renewal reminder.** An email 7 days before every yearly renewal, with the amount and a cancel link. It reduces disputes.
- **Cancel flow.** Two clicks from `/account/billing/`. Step one offers a pause of one, two or three months (Verify that the provider supports pausing; if not, omit the offer) and, for monthly subscribers, a switch to yearly. Step two cancels at the end of the paid period. One optional question: "Why are you leaving?"
- **Failed payments.** The provider retries; the site emails the user on the first failure with a link to update the card, and keeps entitlements for 7 days (`Billing:PastDueGraceDays`).
- **Win-back.** One email 30 days after expiry listing what was added since, and one at 90 days with a one-month coupon. Sent only to users who accepted marketing email (Danish Marketing Practices Act rules on electronic marketing; Verify the existing-customer exception with a lawyer). No further win-back email after that.

---

## 7. Payments

### 7.1 Merchant of record (decision MON-3)

**Choice: Polar. Fallback: Paddle.** Not chosen: Lemon Squeezy (being folded into Stripe; do not start new), direct Stripe (the owner would file value added tax in many jurisdictions). Stripe Managed Payments is a watch item only.

| Point | Polar (choice) | Paddle (fallback) | Status |
|---|---|---|---|
| Fee | 4 percent plus 0.40 dollars, plus 1.5 percent for international cards, plus 0.5 percent for subscriptions; small payout fees. About 0.81 dollars (12 percent) on a 6.99 dollar payment | 5 percent plus 0.50 dollars, all-inclusive. About 0.85 dollars (12 percent) | Verify on both pricing pages |
| Value added tax and sales tax | Provider is the seller to the consumer, charges and remits tax worldwide, issues the tax invoice | Same | Verify |
| Payout to a Danish business | Through Stripe Connect to a Danish bank account; sole proprietorship or company | Monthly payout to Danish businesses | Verify, including payout currency and minimum |
| Our tax position | One business-to-business supply to the provider; reverse-charge treatment to be confirmed | Same | Verify with an accountant |
| Chargebacks | Provider holds the card-scheme relationship and handles disputes; a fee per dispute may apply; accounts with high dispute rates can be closed | Same | Verify fee and threshold |
| Euro and dollar prices on one product | Required by MON-2 | Supported | Verify for Polar; if not supported, use the fallback |
| Pause, customer portal, sandbox | Portal and sandbox exist; pause unconfirmed | All three exist | Verify |
| Acceptance of a game-item price-data business | Must be confirmed in writing before any billing task starts | Same; onboarding can be slow | Owner action |

Switch to the fallback if Polar rejects the business, cannot price in both currencies, or cannot pay out to the owner's business. To keep the switch cheap, all provider code sits behind one interface, `IBillingProvider`, with exactly one implementation at a time.

Dispute prevention: 3-D Secure is applied by the provider; no card trials; the billing descriptor contains "VIRTUALECONOMYINDEX" (Verify that it can be set); renewal reminders; refund on first complaint.

### 7.2 Integration specification

**Data (launch schema, `docs/07-data-model.md` section 2.6; decision REPO-4):** `subscriptions` (user, provider customer identifier, plan, billing period, currency, status, current period end, cancel-at-period-end flag, provider subscription identifier, updated time), `billing_webhook_events` (provider event identifier unique, type, processed time, payload), `entitlements`, `affiliate_clicks`. The data model has no separate customer table and no pause-end column; a task that needs one asks for a schema task.

**Checkout flow**

1. A signed-in user presses a plan button on `/pricing/` or `/account/billing/`. Anonymous visitors are sent to sign-in first and returned to the same plan.
2. `POST /account/billing/checkout` (anti-forgery protected) creates a hosted checkout session through `IBillingProvider` with: the provider price identifier from `Billing:Plans:{Plan}:{Interval}:{Currency}`, the user identifier as external reference, the user's email if known, success URL `/account/billing/thanks/`, cancel URL `/pricing/`.
3. The browser is redirected to the provider's hosted checkout. No card data touches the site.
4. The thanks page says "Payment received - your plan activates within a minute" and polls the subscription state for up to 60 seconds. **The return URL never grants anything; only a verified webhook does.**
5. A user with an existing paid subscription is sent to the customer portal to change plan, never to a second checkout.

**Webhook endpoint:** `POST /webhooks/billing/{providerName}` on the web application, excluded from anti-forgery and from the output cache, accepting only requests whose signature validates against `Billing:WebhookSecret` (environment variable) and whose timestamp is within 5 minutes.

**Events to handle** (internal names; map the provider's event names in the implementation task and Verify them in its documentation):

| Internal event | Effect |
|---|---|
| `SubscriptionCreated` | Create or update the `subscriptions` row |
| `SubscriptionActivated`, `PaymentSucceeded` | State `Active`; set period end |
| `SubscriptionUpdated` | Plan, interval, period end, cancel flag |
| `PaymentFailed` | State `PastDue`; send card-update email once |
| `SubscriptionPaused`, `SubscriptionResumed` | State `Paused` or `Active` |
| `SubscriptionCancelled` | State `Cancelled`; entitlements continue to period end |
| `SubscriptionEnded` (revoked or period ended) | State `Expired` |
| `OrderRefunded` | State `Expired` immediately |
| `DisputeOpened` | State `Expired` immediately; flag the account; no new checkout until the owner clears the flag |

**State machine**

| State | Entitled | Entered from | Leaves to |
|---|---|---|---|
| `Trialing` (reserved for promotions; unused at launch) | Yes | none | `Active`, `Expired` |
| `Active` | Yes | new purchase, `PastDue`, `Paused`, `Cancelled` (user resumes) | `PastDue`, `Paused`, `Cancelled`, `Expired` |
| `PastDue` | Yes for `Billing:PastDueGraceDays` (7), then no | `Active` | `Active`, `Expired` |
| `Paused` | No | `Active` | `Active`, `Cancelled`, `Expired` |
| `Cancelled` | Yes until current period end | `Active`, `Paused` | `Active`, `Expired` |
| `Expired` | No | any | `Active` only through a new checkout |

**Idempotency and ordering**

- Insert the provider event identifier into `billing_webhook_events` first; a duplicate key means the event was already handled: answer status 200 and stop.
- After validating an event, fetch the current subscription from the provider API and write that state, instead of trusting the event payload. This makes out-of-order delivery harmless. Ignore any state older than the stored provider updated time.
- Process inside one database transaction; on failure answer status 500 so the provider retries.
- A background job reconciles every non-expired subscription against the provider once per night and logs any difference as an error, which is written to the `application_log` table and appears on `/owner/status` (decision HOST-7). It runs in steps inside the scheduled `/jobs/run` calls and resumes from its saved position (TECH-4).

**Granting and revoking.** The webhook handler writes the `subscriptions` row and the user's `entitlements` row in one transaction (`docs/06-architecture.md` section 7); limits are then computed on read from that row and the plan mapping. The result is cached per user for 60 seconds and the cache entry is removed when a webhook changes that user's subscription.

**Customer portal.** `/account/billing/` shows plan, state, next payment date and amount, and a "Manage subscription" button that creates a provider portal session and redirects. Card changes, invoices, cancellation and plan changes happen in the portal.

**Receipts.** The provider emails the tax receipt as seller of record. The site sends one short welcome email and lists links to provider invoices on `/account/billing/`.

**Testing.** All development uses the provider's sandbox with separate keys (`Billing:Environment` = `Sandbox` or `Production`). Automated tests replay recorded sandbox webhook payloads against the endpoint and cover: duplicate delivery, out-of-order delivery, invalid signature, every transition in the state machine, refund, dispute, and downgrade pausing of alerts. There is no staging environment (decision MIN-3): one Playwright test completes a sandbox checkout with the provider's test card against a local development run, and production billing stays behind `Features:Billing` = `false` until that test and a manual sandbox check have passed.

### 7.3 Rule for moving to a direct payment processor

Move to Stripe as direct seller only when all of these hold: subscription revenue has exceeded 10,000 euro per month for three consecutive months; the owner has an accountant who files the One Stop Shop return; the business is a registered company. The saving is about 5 to 7 percentage points (Verify at that time). The move is a new `IBillingProvider` implementation plus a migration of active subscribers at their next renewal.

---

## 8. Data products

Decision DATA-5 governs everything here: only our own derived data is sold (indexes, rollup history, cross-market aggregates, spreads, liquidity scores). No endpoint, export or dataset returns one marketplace's raw listings or raw price feed. Paid outputs name sources only as contributors to an aggregate. Before any paid plan is sold, the owner checks each source's terms for redistribution limits (owner action).

| Plan | Price per month | Requests per day | History depth | Use | Other |
|---|---|---|---|---|---|
| Free attributed | 0 | 500 with a free key; 30 per hour without a key | 90 days, daily points | Non-commercial and editorial | Attribution required |
| Pro | 24 euro or 29 dollars (hypothesis, decision MON-2) | 5,000 | Full, daily points; hourly for the last 90 days | Commercial | Webhooks, bulk export |
| Developer | 49 euro (59 dollars, plan decision) | 25,000 | Same as Pro | Commercial | 2 keys |
| Business | 199 euro (229 dollars) | 100,000 | Full daily; hourly for 90 days; index constituents and weights | Commercial, display to end users | 5 keys, email support |
| Scale | 499 euro (579 dollars) | 500,000 | Same as Business | Commercial, redistribution of derived figures inside the customer's product | 20 keys, priority support |
| Enterprise | Quote | Negotiated | Negotiated | Contract | Invoice |

- Limits are hard at launch: beyond the daily limit the API answers status 429 with the reset time. Billing for overage per thousand requests is deferred until a customer asks for it.
- **Attribution requirement (free tier):** a visible link reading "Data: virtualeconomyindex.com" pointing to the relevant page, on every page or message that shows the data. Stated in the API terms and returned in every response as an `attribution` field.
- **Free under decision PROD-6.** Index values, daily closes (including the daily-close CSV on each index page), embeds and the monthly open dataset of daily aggregates are free to quote and embed with attribution under Creative Commons Attribution 4.0. What is sold is depth and convenience: full intraday history, bulk export, commercial API volume, webhooks and custom reports.
- **Bulk datasets.** One file per game and year (CSV and Parquet) of hourly history and the fields that the free monthly open dataset does not carry. 99 to 499 euro per dataset (Estimate). Free to academics and students in return for a citation.
- **Index licensing.** Anyone, including commercial users, may quote, chart and embed index values and daily closes free with attribution (Creative Commons Attribution 4.0, decision PROD-6). What can be licensed by contract is what the open licence does not give: intraday values, a constituents-and-weights feed, service commitments, or display without attribution: 500 to 2,000 euro per month (Estimate).
- **Custom reports.** The quarterly "State of the virtual economy" report is free. Bespoke cuts cost 1,000 to 5,000 euro (Estimate), Phase 5.
- **Sponsored research.** 2,000 to 10,000 euro (Estimate). Rules: labelled "Sponsored by" at the top; methodology written and published by us; the sponsor cannot change findings; no gambling sponsors; the sponsor is named on `/legal/affiliate-disclosure/`.
- **Newsletter sponsorship.** Opens for sale at 5,000 confirmed subscribers, which the growth playbook does not expect within 24 months on the median path (its estimate is about 450 at month 12), so no income from it is planned. Format: one text block of at most 60 words with one link through `/go/`, labelled "Sponsored", placed after the first section, one sponsor per issue. Rate: 25 dollars per thousand opens (range 15 to 35, Verify against industry rates), minimum 100 dollars per issue. At 10,000 subscribers and a 45 percent open rate that is about 110 dollars per issue.

---

## 9. Legal and compliance checklist for money

| Item | Rule | Who |
|---|---|---|
| Danish Marketing Practices Act labelling | Every affiliate link, featured module, sponsored article and sponsored newsletter block is labelled at the point of display, before the click. A footer disclosure alone is not enough. Paid placement and the main ranking parameter (price) are disclosed above each table. Verify section numbers with a lawyer | Agents implement; owner approves text |
| Business registration | The owner decides between a sole proprietorship (enkeltmandsvirksomhed) and a private limited company (anpartsselskab) and registers in the Central Business Register before applying to AdSense or the merchant of record. Recommendation: sole proprietorship to start; private limited company before signing the first paid featured-marketplace or data licence contract | **Owner action** |
| Value added tax | Registration is mandatory above 50,000 Danish kroner annual turnover (Verify). Advertising income from Google Ireland and income from foreign affiliate programmes are business-to-business services with reverse charge and must be reported. Subscription sales go through the merchant of record. The owner confirms the set-up with an accountant | **Owner action** |
| Terms of sale | `/legal/terms/` states: the merchant of record is the seller; plan contents; renewal; price changes; the refund policy of section 6.1; a data licence (personal use on Plus, commercial per API plan); an anti-scraping clause; governing law Denmark | Content task; owner approves |
| Right of withdrawal | Consumers in the European Union have 14 days to withdraw from a digital subscription unless they expressly waive it for immediate access. This plan does not ask for a waiver: the 14-day refund satisfies the right. Verify how the merchant of record words this at checkout | Owner verifies |
| Financial-advice disclaimer | On index, movers, statistics and forecast pages, and in the footer of the newsletter: "Informational only, not financial, investment or tax advice. Virtual items are not regulated financial instruments; they can lose all value and the publisher of the game can change or remove them at any time. Past prices do not indicate future prices." No "guaranteed", "risk-free" or "safe investment" wording anywhere | Agents |
| Minors | Accounts require a declared age of 16 or over (Verify the Danish age of digital consent). Checkout requires a ticked statement: "I am 18 or older, or I have the cardholder's permission." No personalised advertising for accounts under 18. No marketing that urges minors to buy. Blocked advertising categories of section 1.3 | Agents; owner verifies |
| Gambling | Section 1.3. Written view from Spillemyndigheden on case-related content if in doubt | **Owner action** |
| Records | Keep contracts for five years. The click log and the consent log follow the retention periods of `docs/08-data-sources-and-compliance.md` section 8.1 (24 months; life of the consent plus 2 years) | Owner |

---

## 10. Milestone plan

### 10.1 What is switched on in each phase

| Phase | Switched on | Measurable trigger |
|---|---|---|
| 0 Foundation and measurement | `_AdvertisingSlot` partial present in the base templates, every slot disabled and taking no space (decision MON-7). `/ads.txt` in `Placeholder` mode. Entitlement service with the free mapping only. Billing and affiliate tables in the launch schema. No consent platform, advertising network, payment provider or affiliate account is needed in this phase (decisions MIN-1, MIN-5) | Skeleton deployed |
| 1 Pilot: Counter-Strike 2 core and a second-vertical pilot | Pricing experiment on the test version of `/pricing/` (section 6.3). `/go/{marketplace}/` with click logging on every outbound link. Disclosure text and `/legal/affiliate-disclosure/`. Affiliate parameters for each programme joined. Privacy, cookie and terms pages | First marketplace comparison table live |
| 2 Build what the tests support | Free-tier limits enforced (50 alerts, one watchlist of 200 entries, 3 portfolios, 90 days). Founding-partner offers sent. Upgrade prompts hidden behind `Features:Billing` = `false` | Accounts live |
| 3 Money and reach | Merchant of record integration, checkout on `/pricing/`, Plus and Pro at the tested prices, only if the pricing experiment passed. Consent platform, then AdSense, then Google Analytics, when the advertising trigger is met. Free attributed API and Pro API | Subscriptions: pricing experiment reported and decision MON-2 updated, 500 registered accounts and provider acceptance in writing. Advertising: cohorts 1 and 2 at least 70 percent indexed and 15,000 monthly sessions (about month 10 on the median path of EVD-1, so usually after this phase) |
| 4 Scale the winning vertical | Each item when its traffic trigger is met, in whichever phase that falls; under EVD-1 most fall after month 12. NitroPay at 100,000 monthly page views. Paid featured-marketplace fees from 100,000 monthly sessions. Metered API plans at the first commercial enquiry or 250,000 sessions. Regional pricing decision. Newsletter sponsorship at 5,000 subscribers | As stated |
| 5 Breadth | Split test at 500,000 page views (Playwire) and 1,500,000 (Venatus). Direct sponsorship at 1,000,000 sessions. Index licensing, datasets, custom reports, sponsored research. Review of the direct-processor rule | As stated |

### 10.2 Owner actions, in order

None of these is needed before launch (decision MIN-5); the owner's launch steps are in `docs/13-owner-checklist.md`. Each step is done in the phase named, when the feature that needs it is being built (decision MIN-1).

1. Decide the company form and register in the Central Business Register (before Phase 3; needed for steps 5 and 9).
2. Open a business bank account (with step 1, before Phase 3).
3. Send the outreach email of section 5.4 to GamerPay, Skinport, SkinBaron and CSFloat (first week; decision DATA-6; launch does not wait for replies).
4. Join the public affiliate programmes of DMarket and Tradeit.gg and record their terms (Phase 1).
5. Apply to Polar; describe the business accurately (price data for game items, no trading, no gambling); obtain written acceptance. If refused, apply to Paddle (start of Phase 3, when billing is built, decision MIN-1; approval can be slow, so billing stays behind its switch until acceptance). No billing task starts before the pricing experiment has reported (decision MON-2).
6. Verify Polar's fee page, two-currency pricing, pause support, payout to Denmark and dispute fee; record the answers in `docs/01-decisions.md` under MON-3.
7. Approve the privacy, cookie, terms and "How we make money" pages; optionally buy one lawyer's review of them, the gambling position and the minors rules (not needed before launch; before Phase 3 money features at the latest).
8. Speak to an accountant about value added tax registration, reverse charge and the merchant of record contract.
9. Apply to Google AdSense when the Phase 3 trigger is met; in the same session block the categories of section 1.3 and configure Privacy and messaging with an equal "Do not consent" button.
10. Create the Google Analytics property only after step 9 is live.
11. Apply to NitroPay in the first month with 100,000 page views; ask for the revenue share in writing.
12. Send the paid featured-marketplace offer with click statistics to every marketplace that received more than 500 clicks in a month.
13. At 500,000 page views, ask Playwire, and at 1,500,000 Venatus, for written terms and a minimum guarantee.
14. Re-check the blocked advertiser categories on the first day of every month.
