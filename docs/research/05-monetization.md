# 05 - Monetization research for virtualeconomyindex.com

Date: 2026-12-16. Scope: display ads, affiliates and sponsorship, gambling-adjacent money, subscriptions, data products, payment and tax plumbing from Denmark, and a revenue model.

## 0. Read this first: how far each number can be trusted

The web-fetch budget for this session (shared with the other research agents) ran out after about a dozen page loads, and direct downloads of the competitor domains were blocked by the session's network policy. Search returned page titles and URLs only. Every figure below therefore carries one of three labels:

- **[V]** verified today on the page named in Sources.
- **[K]** background knowledge (accurate to roughly mid-2026), not re-checked today. Treat as a starting point and confirm on the official page before committing.
- **[E]** my estimate or modelling assumption.

Sections 3 (affiliate rates) and 5 (competitor subscription prices) are mostly [K]. A follow-up pass of about 40 page loads would close the gaps; the exact pages are listed in section 9.

## 1. Display advertising networks

### 1.1 What comparable sites run (ads.txt check)

| Site | Result | Network |
|---|---|---|
| poe.ninja | [V] `managerdomain=ezoic.ai`, 153 lines | Ezoic |
| futbin.com | [V] `managerdomain=venatus.com`, `ownerdomain=bettercollective.com`; Better Collective also manages Nordic, BR, NL, FR, ES, BE sales | Venatus plus owner's direct sales house |
| ge-tracker.com | [V] ads.txt redirects to `config.playwire.com` | Playwire |
| rolimons.com | [V] ads.txt redirects to `api.nitropay.com` | NitroPay (Nitro, owned by Overwolf) |
| backpack.tf | [V] ads.txt redirects to `api.nitropay.com` | NitroPay |
| pricecharting.com | [V] ads.txt redirects to `srv.adstxtmanager.com` (Ezoic's ads.txt tool); the file itself was not read | Probably Ezoic, unconfirmed |
| steamanalyst.com | [V] one line, `google.com` | AdSense only |
| csgoskins.gg | Not reachable (site refused the request) | Unknown |
| pricempire.com | Not reachable; a `/advertise` page exists but was not read | Unknown |

Takeaway: game-tool and price-database sites cluster on the three gaming specialists (NitroPay, Venatus, Playwire) plus Ezoic. None of the checked sites uses Mediavine or Raptive.

### 1.2 Entry requirements and terms

| Network | Minimum to join | Revenue share to publisher | Payment | Fit for a short-session data tool |
|---|---|---|---|---|
| Google AdSense | None [K] | 68% of advertiser spend on content ads [K] | Monthly, about 21 days after month end, EUR 70 threshold [K] | Works from day one; lowest yield. Use as the launch baseline. |
| Ezoic | Historically none [K]. A 2026 article title reports a rise to a 250,000 threshold; not confirmed today | About 90% claimed [K] | Net-30, USD 20 minimum [K] | Used by poe.ninja. Heavy script; test Core Web Vitals impact. |
| Journey by Mediavine | [V] 5,000 sessions per month from US, UK, CA, AU, DE, FR or NL; domain at least 4 months old | 70% plus loyalty bonuses [K] | Net-65 [K] | Possible early step because Germany counts. Mediavine screens for "original, audience-first content"; a pure tool site may be declined. |
| Mediavine (main) | [V] USD 5,000 annual ad revenue (replaced the 50,000-session rule) | 75%, rising to about 90% with loyalty and scale [K] | Net-65 [K] | Same content caveat. |
| Raptive | 25,000 monthly page views per a Search Engine Journal headline (2025); majority of traffic from US, UK, CA, AU, NZ [K] | 75% [K] | Net-45 [K] | Poor fit: the geography rule fails with a DE/PL/BR/TR/RU/CN mix. |
| NitroPay (Nitro) | [V] 100,000 monthly views (Nitro's blog, 2026); smaller sites by manual approval | Not published; about 80% is commonly reported [K, unconfirmed] | [V] Net-7 per Nitro's own blog | Best fit. Gaming-only demand, ad-block recovery built in (Blockthrough), real-time reporting, used by rolimons and backpack.tf. |
| Playwire | [V] 500,000 monthly page views for managed service; 100,000 for self-service; wants strong US/UK/CA share | Not published | [V] Net-60 | Good at scale; strong video and direct sales. Used by GE Tracker. |
| Venatus | [V, via competitor Nitro's blog] 1.5 million monthly page views with at least 20% from tier 1 | Not published | [V, same source] Net-90 | Strongest brand-direct gaming sales in Europe. Used by Futbin. Late-stage option. |
| Publift | About USD 2,000 monthly ad revenue [K] | Not published; about 80% [K] | Net-30 to net-60 [K] | Generalist; fine but no gaming edge. |
| Snigel | About USD 50 per day in ad revenue (Playwire's 2023 roundup) [V for that source] | Not published | Net-60 [K, unconfirmed] | Generalist, Europe-based. |
| Freestar | 1 million monthly page views and 6 months of history (Playwire's 2023 roundup) [V for that source] | Not published | Net-60 [K, unconfirmed] | Large publishers only. |
| Setupad | About 100,000 monthly visitors [K] | About 80% [K] | Net-60 [K] | EU-based, decent for European traffic; fallback. |
| Monumetric | 10,000 monthly page views; USD 99 setup fee below 80,000 [K] | About 70% [K] | Net-60 [K] | Slow onboarding; skip. |

### 1.3 Revenue per thousand sessions

Verified data points (Nitro network report, published November 2026, 806 domains, 4.17 billion sessions, January to July 2026) [V]:

- "Game Tools and Calculators" sites earn 52% more per session than the Nitro network average; game wikis and databases earn 16% more.
- US sessions earn about 57% more than the global baseline. US, CA, UK, Western Europe and AU clear at 3 to 5 times global average CPM.
- Trading card and tabletop browser properties reach USD 25 to 35 per thousand US sessions, but those are long-session game sites, not lookup tools.
- Sticky bottom anchors produce about 39% of net revenue; floating video produces about 10% of revenue from under 5% of units.
- Private marketplace deals pay 2 to 4 times open-auction CPM.

Planning ranges for a price-lookup site with 1.5 to 3 pages per session, net to publisher, before ad-block loss [E]:

| Geography | Session RPM (USD), managed header bidding | Same on AdSense only |
|---|---|---|
| United States | 8 to 18 | 3 to 7 |
| Germany, Nordics, UK | 5 to 12 | 2 to 5 |
| Poland | 2 to 5 | 0.8 to 2 |
| Brazil, Turkey | 0.6 to 2 | 0.2 to 0.8 |
| Russia | 0.2 to 0.8 (most Western demand left in 2022; Google suspended monetisation of Russian traffic) [K] | near 0 |
| China | 0.2 to 0.8 (little programmatic demand reaches it) | near 0 |
| **Blended for the stated mix** | **2.5 to 6** | **1 to 2.5** |

After ad-block (section 2.3) the realised blended figure is about USD 2 to 5 per thousand sessions on a gaming specialist network. That is the ad assumption used in section 8.

### 1.4 Recommended sequence

1. Launch to about 50,000 sessions: AdSense with two or three fixed slots, or no ads at all while building trust and links. Revenue here is trivial (tens of dollars); speed and reputation matter more.
2. At 5,000 qualifying sessions: apply to Journey as an experiment only if content pages (guides, reports) exist.
3. At 100,000 monthly page views: apply to NitroPay. This is the main target.
4. At 500,000 to 1.5 million page views: run a 30-day split between NitroPay, Playwire and Venatus; keep the winner. Ask each for a written revenue-share figure and a minimum-guarantee offer.
5. From 1 million sessions: sell direct sponsorship yourself and route it through the ad server as house line items.

## 2. Ad layout that protects Core Web Vitals and trust

### 2.1 Rules to build in from the first template

- **Reserve every slot.** Fixed `min-height` containers per breakpoint (for example 250 px for a 300x250, 90 px for a leaderboard, 50 to 100 px for mobile anchor). Target layout shift under 0.1. Never let an ad collapse and reflow a price table.
- **Lazy load below the fold.** Request ads when the slot is within about one viewport. Load the ad stack after first paint; keep Largest Contentful Paint under 2.5 s and Interaction to Next Paint under 200 ms.
- **One sticky bottom anchor** on mobile and desktop, dismissible, under 30% of viewport height. It is the single highest-earning unit in the Nitro data (39% of revenue) [V].
- **Refresh:** only viewable slots, only while the tab is active, 30 seconds minimum, declared to the exchange (Google Ad Manager requires declaration) [K]. Cap refreshes per page view.
- **Video:** one floating outstream player on desktop, muted, closable, never on tool pages where the user is typing or comparing. No autoplay with sound.
- **No ads inside data.** Never place a unit between table header and rows, inside charts, or styled like a marketplace price row. Label sponsored marketplace rows "Sponsored".

### 2.2 Coalition for Better Ads standards [K]

Chrome filters all ads on sites that fail. Banned on desktop: pop-ups, auto-playing video with sound, prestitials with countdown, large sticky ads. Banned on mobile: pop-ups, prestitials, ad density above 30% of main content height, flashing animation, auto-playing video with sound, postitials with countdown, full-screen scroll-over, large sticky ads (over 30% of the screen). Practical budget: at most three display units plus one anchor per page on mobile.

### 2.3 Ad-block

- General population: roughly 30% of internet users block ads; among young male PC gamers 40 to 60% on desktop is a normal planning figure [K]. Mobile is lower (10 to 20%). An AdExchanger piece titled "Gamers love ad blockers" and the eyeo 2026 report were located but not read.
- Plan for 25 to 40% of sessions producing no ad revenue [E].
- Recovery options: Acceptable Ads via Blockthrough (bundled with NitroPay [V]) recovers part of blocked inventory at lower CPM; a polite "support us or go ad-free" prompt; never a hard wall on a site that depends on links and goodwill.

### 2.4 Ad-free as a subscription perk

Make "no ads" the first benefit of the cheapest paid tier. At a blended USD 3 to 5 per thousand sessions, a heavy user with 60 sessions a month is worth about USD 0.20 to 0.30 in ads; a EUR 5.99 subscriber is worth more than 20 times that. There is no cannibalisation risk.

## 3. Affiliate programmes and direct sponsorship

Skin marketplaces earn a 2 to 12% seller fee and typically share part of that fee, not part of the basket. Net to the affiliate is usually 0.5 to 3% of traded value [E].

| Programme | Model and rate | Cookie | Join and payout | Confidence |
|---|---|---|---|---|
| Skinport | No open programme; partner deals by direct contact | n/a | Email partnerships | [K] |
| CSFloat | No public affiliate programme known; 2% seller fee leaves little to share | n/a | Direct contact | [K] |
| DMarket | Public programme; share of DMarket's fee on referred users' trades; rate not confirmed | Account-bound (lifetime referral) | Sign up at dmarket.com/affiliate-program [V page exists]; paid to DMarket balance | Rate unverified |
| Tradeit.gg | Public programme; share of trade commission (figures of up to about 35% of fee are advertised) | Account-bound | Dashboard sign-up; balance or crypto payout | [K], unverified |
| SkinBaron | Partner programme by application (German company) | Unknown | Direct | Unverified |
| Skinbid | Referral code, share of fee | Account-bound | In-account | Unverified |
| CS.MONEY | Partner programme by direct contact; bespoke terms for larger sites | Unknown | Direct | Unverified |
| BitSkins | Public affiliate programme, share of sale fee | Account-bound | In-account | Unverified |
| Waxpeer | Referral programme, small share of sales | Account-bound | In-account | Unverified |
| White.market | Referral programme | Account-bound | In-account | Unverified |
| GamerPay | Copenhagen-based marketplace; referral or partner deal by contact. Worth a direct conversation as a local first sponsor | Unknown | Direct | Unverified |
| Skins.cash | Affiliate programme, share of each instant sale | Account-bound | In-account | Unverified |
| Eneba | Public affiliate programme (eneba.com/become-affiliate [V page exists]); single-digit percent of sale | About 30 days | Own platform | Rate unverified |
| Kinguin | Public programme; about 5% of sale | About 30 days | Own platform | [K] |
| G2A (Goldmine) | Public referral programme; low single-digit percent | Account-bound | G2A wallet or bank | [K]; reputational baggage |
| Humble | 5% on store, 15% of the "Humble tip" on bundles, fixed bounty for new Choice members | 30 days | Impact | [K] |
| Fanatical | About 5% new customers, lower for returning | 30 days | Impact or CJ | [K] |
| Green Man Gaming | Up to about 5% new, 2% returning | 30 days | Impact | [K] |
| Amazon Associates | US: video games and consoles 1%, digital games 2%, PC components 2.5%; EU stores similar | 24 hours | Open sign-up per country store; net-60; gift card, bank | [K] |
| TCGplayer | About 5% or less on Impact; terms tightened after eBay bought the company | 7 days | Impact | [K], unverified |
| eBay Partner Network | 1 to 4% of sale by category with per-item caps; trading cards and collectibles at the lower-middle of that range | 24 hours | Open sign-up; monthly, USD 10 minimum | [K] |
| Cardmarket | No public affiliate programme known | n/a | n/a | [K] |

Notes:

- **Open programmes pay little; direct deals pay.** The skins marketplaces that matter most (Skinport, CSFloat, CS.MONEY, SkinBaron) deal directly. Expect a hybrid: flat monthly fee for a "featured marketplace" badge and top-of-table placement, plus revenue share or a bounty per first purchase.
- **Featured placement pricing:** no public rate card was found for csgoskins.gg. pricempire.com has an `/advertise` page (not readable today). My estimate [E]: USD 500 to 2,000 per month per sponsor at 250,000 to 1 million monthly sessions, and USD 3,000 to 10,000 or more per sponsor at several million sessions with strong buyer intent. Validate by asking two marketplaces for their affiliate manager's standard offer.
- **Disclosure:** EU consumer law and the Danish Marketing Practices Act require clear labelling of paid ranking. Keep the default sort by real price; mark sponsored rows. This is also the trust position that separates an "index" from an affiliate farm.
- **Tracking:** build one internal `/go/{marketplace}/{item}` redirect with server-side click logging from day one so every later deal can be measured and renegotiated.

## 4. Gambling-adjacent money

**How lucrative:** it is the best-paying demand in the niche. Case-opening, skin-betting and crypto-casino brands pay revenue share of 20 to 40% of net gaming revenue or USD 20 to 100 or more per depositing player [K]. A skins site that took this money could plausibly double or triple its income per visitor [E].

**Risks:**

- **Danish criminal law.** The Danish Gambling Act makes it an offence to promote gambling that has no Danish licence when aimed at Denmark, and the regulator treats affiliates as promoters [K]. Spillemyndigheden has obtained court orders to block skin-betting sites since 2018 and 2019 and had 83 illegal operators blocked in one February 2024 order [V, headlines]. Skin-gambling and case-opening sites hold no Danish licence. A Denmark-resident operator is directly reachable by this regulator. Get a lawyer's opinion before any exception.
- **Minors.** The audience starts at 16. Promoting gambling to minors is the aggravating factor regulators and journalists look for.
- **Valve.** In 2025 Valve banned skin-gambling and case-opening sponsors from CS2 tournaments and team jerseys [V, multiple headlines]. Direction of travel is clear; Steam API access and goodwill are at stake.
- **Ad networks.** AdSense and the gaming networks restrict gambling content and will not serve brand campaigns next to it; brand-safety vendors classify the whole domain [K].
- **Search.** No direct penalty for gambling links, but gambling-heavy link profiles and affiliate-first pages are what Google's reviews and spam updates target; it also closes off press, Wikipedia and academic citations that an "index" needs [K].
- **Payments.** Stripe, Paddle and Polar prohibit or restrict gambling-related businesses; association can cost the merchant account that carries subscriptions [K].

**Recommendation: do not take it.** No case-opening, skin-betting or casino advertising, affiliate links, sponsored posts or "best case sites" pages. Write it into a public editorial policy and use it as a selling point to brand advertisers, press and regulators. Block the gambling category in the ad network console. Cover the sector only as journalism and data (odds, market size, regulatory news) with no outbound tracking links. The forgone revenue is real, but the downside is criminal liability in the operator's home country and loss of the three assets the plan depends on: search trust, ad network access and payment processing.

## 5. Subscription benchmarks

| Product | Paid offer | Price | Confidence |
|---|---|---|---|
| Pricempire | Consumer premium (portfolio, alerts, comparisons) and separate API plans | Consumer roughly USD 5 to 10 per month; API from tens to low hundreds of dollars per month | [K], unverified |
| CSGOSKINS.GG | No consumer subscription known; revenue from ads and marketplace partners | n/a | [K] |
| CSFloat | Free tools; earns a 2% seller fee on its marketplace | n/a | [K] |
| SteamAnalyst | Legacy premium tier; today AdSense only on ads.txt [V] | Low single digits per month | Unverified |
| GE Tracker (Old School RuneScape) | Premium: more alerts, longer graphs, profit tracker, ad-free | About USD 4 to 5 per month, cheaper yearly | [K], unverified |
| poe.ninja | None; ads (Ezoic [V]) and donations | n/a | [K] |
| Futbin | Premium tiers: ad-free, faster price refresh, alerts | About USD 3 to 9 per month | [K], unverified |
| Rolimons | Ads (NitroPay [V]); no major subscription known | n/a | Unverified |
| PriceCharting | Premium for collectors; "Legendary" tier with API and price-guide downloads | About USD 6 per month; about USD 49 per month | [K] |
| CoinGecko | Consumer premium (ad-free, more alerts); API tiers | Premium about USD 5 to 10 per month; API historically USD 129, 499, 999 per month. Search results show price changes in February and August 2026, not read | [K], changed in 2026 |
| CoinMarketCap | API tiers | Free, then about USD 29, 79, 299, 699 per month | [K] |
| backpack.tf | Premium: ad-free, alerts, listing boosts | About USD 5 per month | [K] |
| Skinledger, CSROI, portfolio trackers | Portfolio history, ROI, exports | Typically EUR 3 to 8 per month | Unverified |

Public subscriber counts for these products: none found. Conversion benchmarks [K]: consumer freemium tools convert 1 to 5% of registered active users, which is usually 0.1 to 0.5% of monthly unique visitors when most traffic is anonymous search traffic. Annual plans typically take 30 to 50% of sign-ups when discounted by about two months.

### Recommended price ladder

| | Free | Plus (enthusiast) | Pro (professional and API) |
|---|---|---|---|
| Monthly | EUR 0 | EUR 5.99 / USD 6.99 | EUR 24 / USD 29 |
| Yearly | | EUR 49 / USD 59 | EUR 228 / USD 279 |
| Ads | Yes | None | None |
| Price history | 90 days, daily points | Full history, hourly points | Full history, raw ticks where held |
| Alerts | 3, email only | 50, email, Discord and push; float and pattern filters | 500, webhooks |
| Portfolio | 1 inventory, current value | 5 inventories, profit and loss over time | Unlimited, multi-account |
| Screeners and index tools | Top lists | Custom screeners, cross-market spread view, saved views | Same plus bulk compare |
| Export | None | CSV, 10 per day | CSV and Parquet, unlimited within fair use |
| API | Public keyless endpoints, heavily rate-limited, attribution required | Personal key, 1,000 calls per day, non-commercial | 100,000 calls per month, commercial use, then metered |
| Community | Public Discord | Supporter role | Private channel, priority support |

Prices are shown tax-inclusive to consumers in the EU. Regional pricing (about 40 to 50% lower in BR, TR, PL) lifts conversion in exactly the countries where ads pay least; a merchant of record supports this through per-country price lists.

## 6. Data products beyond subscriptions

| Product | Shape | Price guidance | Notes |
|---|---|---|---|
| Metered API | Developer EUR 49, Business EUR 199, Scale EUR 499 per month, enterprise by quote; overage per 1,000 calls | Benchmarks: PriceCharting about USD 49; CoinMarketCap USD 29 to 699; CoinGecko USD 129 to 999 [K] | Check each marketplace's terms on redistribution before selling their prices. Sell the derived index and aggregates first. |
| Bulk history | One-off Parquet or CSV dumps per game and year | EUR 99 to 499 per dataset; free sample for academics in return for citation [E] | Citations create links, which feed search. |
| Custom reports | Quarterly "State of the virtual economy" PDF plus bespoke cuts | Public report free; bespoke EUR 1,000 to 5,000 [E] | Free version is the link and press magnet. |
| Index licensing | Named index (for example a CS2 top-100 index) licensed to media, funds, marketplaces | Free with attribution for media; EUR 500 to 2,000 per month commercial display licence [E] | Attribution licence drives brand search. |
| Sponsored research | Marketplace or publisher pays for a labelled study | EUR 2,000 to 10,000 [E] | Keep methodology independent and disclosed. |
| Newsletter sponsorship | Weekly market letter | Typical rates per thousand opens: gaming USD 15 to 35, finance and crypto USD 40 to 100 [K, industry norms] | 10,000 subscribers at 45% open rate and USD 30 is about USD 135 per send. Small until the list is large. |
| Discord paid roles | Role sync from the subscription, not a separate product | Included in Plus and Pro | Discord's own server subscriptions take 10% and have owner-country limits [K]; Polar and similar tools grant roles on purchase. |

## 7. Payment and tax plumbing from Denmark

| Option | Fees | VAT and sales tax | Payout to Denmark | Verdict |
|---|---|---|---|---|
| Stripe plus Stripe Tax | Cards about 1.5% + DKK 1.80 (EEA), 2.5% (UK), 3.25% (international), +2% currency conversion; Billing 0.5 to 0.7%; Stripe Tax 0.5% per transaction [K] | You are the seller. Register for Danish VAT (25%) and the EU One Stop Shop at Skattestyrelsen; file quarterly. UK, Norway, Switzerland, Australia and others tax foreign digital sellers, several from the first sale; US states apply thresholds [K] | Daily to weekly to a Danish bank account in DKK or EUR; sole proprietorship or ApS both supported | Cheapest (about 3 to 4% all-in) but you carry the global tax filings. |
| Stripe Managed Payments | About 3.5% on top of processing [K, unconfirmed] | Stripe is merchant of record | As Stripe | Newer product; check country and feature coverage. |
| Paddle | 5% + USD 0.50, all-inclusive [K] | Paddle is merchant of record; handles VAT worldwide, invoices, fraud | Monthly payout; supports Danish businesses | Proven, approval can be slow for consumer gaming-adjacent sites. |
| Lemon Squeezy | 5% + USD 0.50, +1.5% non-US cards, further surcharges [K] | Merchant of record | Bank or PayPal | Owned by Stripe since 2024 and being folded into Stripe's own offer; 2026 commentary discusses sellers moving off it. Avoid for a new build. |
| Polar | 4% + USD 0.40, +1.5% international cards, +0.5% subscriptions, small payout fees [K] | Merchant of record | Via Stripe Connect to a Danish account | Cheapest merchant of record for small tickets; built-in Discord role, licence key and API-key benefits; developer-first. Younger company. |

On a EUR 5.99 subscription the fixed fee dominates: Paddle takes about 13%, Polar about 12 to 13% on a non-US card, Stripe plus Tax about 6%. Annual billing roughly halves the percentage, another reason to push yearly plans.

**Recommendation:** start with a merchant of record (Polar first choice, Paddle second) so one developer does not file VAT in dozens of jurisdictions. Revisit direct Stripe when subscription revenue passes roughly EUR 10,000 per month, where the fee difference (about 5 to 7 points) pays for an accountant.

**Chargebacks.** Gaming audiences skew young, use parents' or stolen cards, and dispute more. Card schemes act at around 1% dispute ratio, and Visa's monitoring thresholds tightened in 2025 and 2026 [K]. Mitigations: 3-D Secure on all EEA cards (mandatory anyway), no free trials that need a card, clear billing descriptor, one-click cancel, email receipts before renewal on annual plans, instant refund on first complaint. A merchant of record absorbs the scheme relationship but will still close accounts with high dispute rates.

**Company form.** A sole proprietorship (enkeltmandsvirksomhed) is enough to start and works with all processors; VAT registration is mandatory above DKK 50,000 annual turnover [K]. Move to an ApS before signing sponsorship contracts or licensing data, to limit liability.

## 8. Revenue model

### Assumptions

| Driver | Low | Base | High |
|---|---|---|---|
| Ad revenue per 1,000 sessions, net, after ad-block (50k tier on AdSense) | USD 1.00 | USD 2.50 | USD 5.00 |
| Same at 250k (NitroPay) | 1.50 | 3.50 | 7.00 |
| Same at 1M | 2.00 | 4.50 | 9.00 |
| Same at 5M (direct deals added) | 2.00 | 5.00 | 10.00 |
| Outbound marketplace click-through per session | 3% | 8% | 12% |
| Click to purchase | 1.5% | 3% | 4% |
| Average order | USD 60 | USD 80 | USD 90 |
| Commission as share of order | 1% | 2% | 2.5% |
| Resulting affiliate revenue per 1,000 sessions | USD 0.27 | USD 3.84 | USD 10.80 |
| Unique users | sessions divided by 2.5 | | |
| Paying share of uniques at 50k and 250k | 0.10% | 0.30% | 0.80% |
| Paying share at 1M (dilution from long-tail search traffic) | 0.10% | 0.27% | 0.65% |
| Paying share at 5M | 0.08% | 0.22% | 0.50% |
| Net revenue per subscriber per month after fees and VAT | USD 4.50 | USD 6.50 | USD 9.00 |

All figures [E]. Flat sponsorship and API or data lines are judgement entries.

### Expected monthly revenue (USD)

| Monthly sessions | Case | Ads | Affiliate | Flat sponsorship | Subscriptions (subscribers) | API and data | **Total** |
|---|---|---|---|---|---|---|---|
| 50,000 | Low | 50 | 14 | 0 | 90 (20) | 0 | **about 150** |
| | Base | 125 | 192 | 0 | 390 (60) | 0 | **about 700** |
| | High | 250 | 540 | 0 | 1,440 (160) | 100 | **about 2,300** |
| 250,000 | Low | 375 | 68 | 0 | 450 (100) | 0 | **about 900** |
| | Base | 875 | 960 | 500 | 1,950 (300) | 300 | **about 4,600** |
| | High | 1,750 | 2,700 | 1,500 | 7,200 (800) | 1,000 | **about 14,200** |
| 1,000,000 | Low | 2,000 | 270 | 500 | 1,800 (400) | 200 | **about 4,800** |
| | Base | 4,500 | 3,840 | 2,500 | 7,020 (1,080) | 1,500 | **about 19,400** |
| | High | 9,000 | 10,800 | 6,000 | 23,400 (2,600) | 5,000 | **about 54,200** |
| 5,000,000 | Low | 10,000 | 1,350 | 3,000 | 7,200 (1,600) | 1,000 | **about 22,600** |
| | Base | 25,000 | 19,200 | 10,000 | 28,600 (4,400) | 6,000 | **about 88,800** |
| | High | 50,000 | 54,000 | 25,000 | 90,000 (10,000) | 20,000 | **about 239,000** |

Reading the table:

- Base case is about USD 14 to 19 per thousand sessions in total. Ads are only a quarter of that. Subscriptions and marketplace money carry the business, so product work on alerts, portfolio and outbound price comparison is worth more than ad tuning.
- The low case is what happens with a low-value geography mix, no direct deals and weak product pull: about USD 3 to 5 per thousand sessions.
- The spread between low and high is driven mostly by affiliate click-through and subscription conversion, both of which are product design choices.
- Excluded on purpose: all gambling-adjacent income.

## 9. Open items to verify (about 40 page loads)

1. ads.txt for csgoskins.gg and pricempire.com from a normal browser; read pricempire.com/advertise.
2. Ezoic's 2026 entry threshold; Raptive's geography rule; revenue-share and payment terms asked in writing from NitroPay, Playwire and Venatus.
3. Affiliate terms pages: DMarket, Tradeit.gg, BitSkins, Skins.cash, Waxpeer, White.market, Skinbid, Eneba, Kinguin, G2A, Humble, Fanatical, Green Man Gaming, TCGplayer, eBay Partner Network, Amazon Associates (DE and US).
4. Pricing pages: Pricempire, GE Tracker, Futbin, PriceCharting, CoinGecko (2026 changes), CoinMarketCap, backpack.tf, Skinledger, CSROI.
5. Current fee pages: Stripe Denmark, Stripe Tax, Stripe Managed Payments, Paddle, Polar.
6. Legal opinion on the Danish Gambling Act and affiliate liability; Spillemyndigheden guidance on skin betting.
7. Ad-block share for gaming audiences in the eyeo 2026 report.

## Sources

Read today:

- https://www.mediavine.com/?p=19304 (Mediavine and Journey requirements, modified 17 November 2026)
- https://blog.nitropay.com/nitro-vs-playwire-vs-venatus-which-ad-network-is-right-for-gaming-publishers/ (April 2026, updated July 2026; Nitro's own comparison)
- https://www.playwire.com/blog/eligibility-requirements-for-working-with-the-top-ad-monetization-platforms (December 2023)
- https://ppc.land/browser-games-generate-9-7-of-nitro-network-earnings-on-4-1-of-sessions/ (November 2026)
- https://poe.ninja/ads.txt
- https://www.futbin.com/ads.txt
- https://steamanalyst.com/ads.txt
- https://www.ge-tracker.com/ads.txt (redirect to config.playwire.com)
- https://www.rolimons.com/ads.txt (redirect to api.nitropay.com)
- https://backpack.tf/ads.txt (redirect to api.nitropay.com)
- https://www.pricecharting.com/ads.txt (redirect to srv.adstxtmanager.com)

Located by search, title only (not read):

- https://www.searchenginejournal.com/raptive-drops-traffic-requirement-by-75-to-25000-views/558780/
- https://ppc.land/is-your-site-finally-ready-the-new-math-behind-premium-ad-network-approvals/
- https://newormedia.com/blog/?p=1430 (Ezoic threshold change, 2026)
- https://www.productiveblogging.com/everything-you-need-to-know-about-journey-by-mediavine/
- https://www.publift.com/blog/nitropay-alternatives
- https://pricempire.com/advertise
- https://dmarket.com/affiliate-program
- https://tradeit.gg/blog/best-gaming-affiliate-programs/
- https://www.eneba.com/bg/become-affiliate
- https://backlinko.com/gaming-affiliate-programs
- https://www.coingecko.com/en/api/pricing
- https://costbench.com/changelog/coingecko-api-price-decrease-2026-02-3/
- https://dupple.com/learn/cheapest-merchant-of-record-platforms
- https://alexcloudstar.com/md/blog/merchant-of-record-indie-saas-2026/
- https://dev.to/devtoolpicks/polar-vs-lemon-squeezy-vs-creem-in-2026-which-mor-is-right-for-indie-hackers-506m
- https://europeangaming.eu/portal/compliance-updates/2019/04/10/43123/danish-authorities-to-cease-illegal-skin-gambling-sites/
- https://www.casino.org/news/skin-betting-gets-attention-of-denmarks-regulators-as-illegal-sites-are-blocked/
- https://sbcnews.co.uk/europe/2024/02/28/spillemyndigheden-gets-court-approval-to-block-83-illegal-operators/
- https://dotesports.com/counter-strike/guides/cs2-skin-sponsorship-ban
- https://www.strafe.com/news/read/valve-bans-skin-gambling-sponsors-from-all-cs2-events/
- https://www.esports.net/news/industry/valve-bans-teams-from-promoting-skins-gambling-and-case-opening-sites
- https://www.adexchanger.com/publishers/gamers-love-ad-blockers-so-this-site-found-another-way-to-show-them-ads/
- https://eyeo.com/wp-content/uploads/2026/05/eyeo_2026-ad-blocking-report.pdf
