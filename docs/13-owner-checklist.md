# Owner checklist

> **Owner decision, 2026-12-16: build everything as planned.** Features this document calls conditional on a demand test or a gate are built in their phase regardless; the tests and gates run as measurement only (decision EVD-3 in `01-decisions.md`, which wins over this document).

Everything only the owner (one developer in Denmark) can do, in the order to do it. Each line is one task of `docs/tasks/OWN-owner-actions.md`; open that file for the exact steps. Secrets never pass through an agent: they go into GitHub Actions secrets or the environment files on the server. Every euro and dollar figure below is an estimate from late 2026.

Line format: identifier, action. Time; cost. Unblocks.

## Before any agent starts (day 1)

- [ ] **OWN-001** Create the GitHub repository, protect `main`, allow workflows to publish images and create the `staging` and `production` environments. 30 minutes; free. Unblocks every agent task and the delivery workflows.
- [ ] **OWN-002** Create six mailboxes at simply.com and note the mail DNS records. 30 minutes; free. Unblocks ingestion (the crawler contact address), all sign-ups and the permission emails.
- [ ] **OWN-003** Open a Cloudflare account, add the zone on the free plan and create two API tokens. 30 minutes; free. Unblocks the server, DNS and backups.
- [ ] **OWN-004** Choose and order the server, create the deploy user, add three GitHub secrets and write the base secrets. 60 to 90 minutes; 10 to 25 euro a month. Unblocks staging, production and price archiving.
- [ ] **OWN-005** Move the name servers to Cloudflare and create the DNS records. 45 minutes plus up to 24 hours of waiting; free. Unblocks every hostname, Search Console and the email provider.
- [ ] **OWN-006** Activate Cloudflare R2 and create the backup bucket. 20 minutes; free up to 10 GB. Unblocks nightly backups.
- [ ] **OWN-007** Open a Sentry account in the European Union region and store the DSN. 15 minutes; free. Unblocks exception monitoring.
- [ ] **OWN-008** Open a Grafana Cloud account and store the OpenTelemetry values. 20 minutes; free. Unblocks metrics, logs and traces.
- [ ] **OWN-009** Create the CSFloat API key. 15 minutes; free. Unblocks the CSFloat connector.
- [ ] **OWN-010** Create the DMarket API key pair. 20 minutes; free. Unblocks the DMarket connector.
- [ ] **OWN-033, step 1 only** Find the simply.com renewal date and price and set a calendar reminder 6 weeks before it. 10 minutes; free. Unblocks the renewal decision under "Later".

## During phase 0

- [ ] **OWN-011** Create the operations bot, the public bot and the public channel in Telegram. 20 minutes; free. Unblocks monitoring alerts now, Telegram alerts and automated posts in phase 2.
- [ ] **OWN-012** Email every launch marketplace for display permission and affiliate terms, and file the replies. 2 hours, then 15 minutes a week; free. Unblocks public display of prices, the legal position and partnerships.
- [ ] **OWN-013** Reserve the brand name on X, Bluesky, YouTube, Steam, Reddit (a founder account) and as a GitHub organisation. 90 minutes; free. Unblocks the footer, the press kit and automated posts.
- [ ] **OWN-014** Verify the domain in Google Search Console, start the BigQuery bulk export and create the reader service account. 60 minutes; free. Unblocks the indexation gate and all search measurement.
- [ ] **OWN-015** Verify the site at Bing Webmaster Tools and generate the IndexNow key. 20 minutes; free. Unblocks IndexNow submissions.
- [ ] **OWN-019** Buy one month of a keyword tool, make the eight exports and the 200-query audit of experiment VAL-E01, and cancel. Start when VAL-001 has written the term lists. One working day; 130 to 140 dollars once. Unblocks gate A (decision EVD-4) and the ordering of cohort 2 and later.

## Before launch

- [ ] **OWN-017** Register the business, open a bank account and put nine questions to an accountant. 2 to 3 hours plus one meeting; registration believed free, accountant 0 to 100 euro a month. Unblocks the legal pages, the payment provider and the advertising application.
- [ ] **OWN-018** Have a lawyer review the privacy policy and terms, write to the gambling authority, and approve the legal pages. 4 hours over two weeks; about 1,000 to 3,000 euro once. Unblocks launch and the Steam Community Market connector.
- [ ] **OWN-020** Join the open affiliate programmes of DMarket and Tradeit.gg and record their terms. 90 minutes; free. Unblocks affiliate links in comparison tables.
- [ ] **OWN-035** Ask Scryfall (and the RuneScape wiki as the fallback) for permission to show their price data in the second-vertical pilot, and file the replies. 45 minutes; free. Unblocks the release of the pilot pages (decision POS-6).

## Phase 2

- [ ] **OWN-022** Apply to Polar (fallback Paddle), obtain written acceptance and create sandbox credentials. 2 hours, then days to weeks of waiting; free to open, about 7 to 12 percent of each payment. Unblocks all billing tasks.
- [ ] **OWN-023** Open the transactional email account at Resend (decision PROD-9) and verify `mail.virtualeconomyindex.com`. 45 minutes; free up to about 3,000 emails a month. Unblocks magic links, email alerts and the weekly email.
- [ ] **OWN-024** Register the Steam Web API key. 10 minutes; free. Unblocks Steam sign-in and inventory value.
- [ ] **OWN-025** Create the Google sign-in credentials. 30 minutes; free. Unblocks Google sign-in.
- [ ] **OWN-026** Create the Discord application, bot and own server. 45 minutes; free. Unblocks the Discord bot and Discord alerts.

## Phase 3

- [ ] **OWN-028** Open developer accounts at the Chrome, Firefox and Edge stores. 60 minutes; 5 dollars once. Unblocks the browser extension release.
- [ ] **OWN-029** Apply for Google AdSense once the traffic trigger is met, and block every gambling-like category. 90 minutes, then days to weeks; free. Unblocks advertising revenue.
- [ ] **OWN-030** Publish the consent message and verify its four points. 45 minutes; free with Google's tool. Unblocks any advertising or analytics tag.
- [ ] **OWN-032** Send the RuneScape wiki message, create the Blizzard client, check marketplace permissions for other Steam games and find four language reviewers. 2 hours; free, later about 100 euro per language. Unblocks expansion tasks EXP-002, EXP-008, EXP-013 and EXP-022 to EXP-025.

## Later

- [ ] **OWN-034** Near the end of phase 4: send the phase 5 permission messages, register at Yandex Webmaster and ask the lawyer about Russian pages. 3 hours; about 100 euro plus legal advice. Unblocks EXP-026 to EXP-040.
- [ ] **OWN-033** Decide before the renewal date whether to keep the simply.com suite, downgrade or move the mailboxes. 45 minutes; saves or costs about 17 euro a month. Unblocks nothing; it corrects the cost plan and decision HOST-3.

## Recurring routines

- [ ] **OWN-016** Weekly from month 1: write helpful comments in the trading communities from the founder account, with no links for three months. 3 to 4 hours a week; free. Unblocks community trust before any post.
- [ ] **OWN-021** Every Monday from the release of cohort 1: read the indexation measurements and open, hold or pause the next cohort. 30 minutes a week plus 2 hours monthly; free. Unblocks each release cohort.
- [ ] **OWN-027** Every Monday from phase 2: read the growth dashboard and log each stop or double-down decision. 20 minutes a week; free. Unblocks channel decisions.
- [ ] **OWN-031** First day of each month from phase 3: re-check blocked advertising categories, the restore test, free-tier usage and the money triggers. 60 minutes a month; free. Unblocks the next advertising network and partner offers.

## Monthly cost by phase

Every figure: verify current price.

| Phase | Hosting | Services | Tools and one-off costs | Monthly total |
|---|---|---|---|---|
| 0 and 1 | Server 10 to 25 euro (plan on 24); simply.com about 0.70 euro in year one | Cloudflare, R2, Sentry, Grafana Cloud, Search Console: 0 | Keyword tool 130 to 140 dollars once; lawyer 1,000 to 3,000 euro once; accountant 0 to 100 euro a month | 11 to 126 euro |
| 2 | As above | Email provider 0, then about 20 dollars above 3,000 emails; payment provider takes about 7 to 12 percent of payments | none | 11 to 145 euro |
| 3 | As above | Consent tool 0; R2 about 0.015 dollars per GB above 10 GB | Chrome store fee 5 dollars once | 11 to 146 euro |
| 4 | Server as above; simply.com about 17.40 euro after renewal unless downgraded | As above | Four language reviews, about 400 euro once | 28 to 163 euro |
| 5 | As above; a larger server if the capacity table in `docs/06-architecture.md` section 10 says so | As above | Russian review about 100 euro once; sanctions advice | 28 to 163 euro plus |

## Facts to verify

| Fact | Where it is used |
|---|---|
| simply.com allows external name servers | OWN-005, decision HOST-3 |
| simply.com renewal price (129.95 Danish kroner a month read) and whether mailboxes survive a downgrade | OWN-033 |
| Server price, availability and disk size on the order day | OWN-004, decision HOST-1 |
| GitHub free plan allows branch protection on a private repository | OWN-001 |
| R2 free 10 GB, price above it, card required | OWN-006 |
| Free-tier limits of Sentry, Grafana Cloud, BigQuery and the email provider | OWN-007, OWN-008, OWN-014, OWN-023, OWN-031 |
| CSFloat listings path; DMarket key scopes | OWN-009, OWN-010 |
| Contact address of each marketplace | OWN-012 |
| Posting through the X API is free; X handle length | OWN-013 |
| Bulk export table names; minimum permission for the URL Inspection API | OWN-014 |
| Subreddit rules and sizes | OWN-016 |
| Registration cost, share capital, value added tax threshold of 50,000 Danish kroner | OWN-017 |
| Steam Subscriber Agreement and Steam Web API terms, re-read with date | OWN-018, OWN-024, decision DATA-4 |
| Exact Danish provisions on affiliate labelling and gambling advertising | OWN-018 |
| Keyword tool price, export limits and licence for stored exports | OWN-019 |
| Each affiliate programme's rate, cookie length and labelling rule | OWN-020 |
| Polar: fees, two currencies per product, payout to Denmark, acceptance of this business | OWN-022, decision MON-3 |
| Steam account must not be limited (5 dollars spent) | OWN-024 |
| Discord verification threshold | OWN-026 |
| Store registration fees | OWN-028 |
| AdSense payout threshold of 70 euro | OWN-029 |
| Consent tool: free, certified, equal "Do not consent" button, standard interface | OWN-030, decision MON-6 |
| RuneScape wiki contact route; Blizzard developer terms | OWN-032 |
| Pokémon TCG API still exists and is free | OWN-034 |
| Wording of every third-party screen | All tasks; note it in the completion note |

## Decisions still to make

1. Confirm `docs/01-decisions.md`: its status is "proposed", to be confirmed in the pull request.
2. Server provider and plan (decision HOST-1, "owner's choice"), and whether to exceed the 25 euro budget if nothing else is orderable (OWN-004).
3. The DNS path if simply.com refuses external name servers (OWN-005).
4. Private or public repository (OWN-001).
5. Company form, and whether to register for value added tax voluntarily (OWN-017).
6. Which law firm, and whether legal question 4 is answered before launch or in phase 2 (OWN-018).
7. Whether to enable display of Steam Community Market prices after the lawyer's answer (decision DATA-4).
8. Whether to display Market.CSGO prices and accept its money (legal question 6).
9. Ahrefs or Semrush (OWN-019).
10. Polar or Paddle (decision MON-3, OWN-022).
11. None for the email provider: Resend is decided (decision PROD-9); switch to Amazon Simple Email Service only if Resend is not usable (OWN-023).
12. Google Privacy and messaging or CookieYes (decision MON-6, OWN-030).
13. Keep, downgrade or leave simply.com (OWN-033).
14. Whether Team Fortress 2 key prices in metal are wanted, and whether German and Polish get Telegram channels (OWN-032, OWN-034).
15. Expansion: confirm the game slugs and index names in `docs/tasks/EXP-expansion.md`, and the eligibility rule for economies with a single exchange (decision PROD-5 requires three marketplaces).
16. Every week: open, hold or pause the next cohort (OWN-021). Every content batch: approve by merging (decision PROD-7).
