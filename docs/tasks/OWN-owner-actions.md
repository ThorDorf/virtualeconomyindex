# OWN: Owner actions

Things only the owner can do: accounts, keys, money, legal choices. Rule MIN-1 of `docs/01-decisions.md`: nothing is set up before the feature that needs it is being built. Before the first agent starts there are two actions in the simply.com control panel and GitHub, about 30 minutes (MIN-5); two more follow when the site answers. `docs/13-owner-checklist.md` says when to do each one and when to start agents. Everything else waits for its phase.

Each task gives the steps, the time, the cost and what to hand back to the agents. Wording of outside websites changes; follow the screen if it differs.

| Task | Title | Phase | When | Provides |
|---|---|---|---|---|
| OWN-004 | Check that the simply.com suite is ready | 0 | Day 1 | owner:hosting-ready |
| OWN-036 | Put six values into GitHub | 0 | Day 1 | owner:github-secrets |
| OWN-005 | Add the scheduled URL in simply.com | 0 | When the site answers | owner:job-schedule |
| OWN-014 | Google Search Console | 0 | When the site answers | owner:search-console |
| OWN-012 | Marketplace permission emails | 0 | Week 1, launch does not wait | owner:marketplace-permission-emails |
| OWN-035 | Permission question for the second-vertical pilot | 1 | Week 2 | owner:pilot-source-permission |
| OWN-019 | Keyword research purchase (optional) | 1 | Any time | owner:keyword-research |
| OWN-021 | Recurring: weekly ten-minute check | 1 | Weekly from launch | none |
| OWN-009 | CSFloat API key | 2 | When its connector is next | owner:csfloat-api-key |
| OWN-010 | DMarket API key pair | 2 | When its connector is next | owner:dmarket-api-key |
| OWN-023 | Transactional email provider | 2 | When sign-in is built | owner:email-provider |
| OWN-024 | Steam Web API key | 2 | When inventory import is built | owner:steam-web-api-key |
| OWN-037 | Battle.net developer client | 2 | Before the WoW Token connector (EXP-014) | owner:blizzard-client |
| OWN-011 | Telegram bot token | 2 | When the Telegram channel is built | owner:telegram-bot-token |
| OWN-026 | Discord application | 2 | When the Discord bot or channel is built | owner:discord-application |
| OWN-013 | Social media accounts | 2 | When automated posting is built | owner:social-accounts |
| OWN-025 | Google sign-in credentials | 3 | When Google sign-in is built | owner:google-sign-in-credentials |
| OWN-017 | Business registration and accountant | 3 | Before the first money | owner:business-registration |
| OWN-018 | Legal review | 3 | Before the first money | owner:legal-review |
| OWN-022 | Payment provider account | 3 | When billing is built | owner:payment-provider-account |
| OWN-030 | Consent platform | 3 | Just before advertising | owner:consent-platform |
| OWN-029 | Google AdSense application | 3 | When traffic justifies advertising | owner:adsense-application |
| OWN-020 | Join public affiliate programmes | 3 | With advertising | none |
| OWN-028 | Browser extension store accounts | 3 | When the extension is ready | owner:browser-extension-store-accounts |
| OWN-032 | Native-speaking reviewers for phase 4 languages | 4 | Start of phase 4 | none |
| OWN-034 | Permission messages for phase 5 economies | 5 | Start of phase 5 | none |

Removed on 2026-12-16 by the minimal-infrastructure decision: GitHub settings beyond the secrets (OWN-001), new mailboxes (OWN-002; the simply.com mailboxes already exist), Cloudflare (OWN-003), moving DNS and a separate server (old OWN-004 and OWN-005 contents), R2, Sentry, Grafana, Bing Webmaster Tools (OWN-006, 007, 008, 015), recurring routines beyond one weekly check (OWN-016, 027, 031), the simply.com renewal decision (OWN-033). Each is an upgrade, done only if a measured problem needs it.

## Before the first agent starts (about 30 minutes, only simply.com and GitHub)

You need no server, no SSH and no command line. Everything runs on the simply.com Standard Suite you already bought, and the agents publish to it by FTP, the same way you publish from Visual Studio today, only automatically on every merge.

### OWN-004 Check that the simply.com suite is ready

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:hosting-ready
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` HOST-1 to HOST-3

**Goal.** The suite can run the site, has HTTPS, and the leaked passwords are changed. Time: 15 minutes. Cost: nothing extra.

**Steps.**
1. Log in at simply.com and open the control panel for `virtualeconomyindex.com`.
2. Check the hosting type. It must say **ASP** (Windows, .NET). If it says PHP, write to simply.com support: "Please switch my Standard Suite for virtualeconomyindex.com to ASP (.NET) hosting." Wait for their answer before you go on; the site cannot run on PHP hosting.
3. Turn on HTTPS: find SSL or Let's Encrypt for the domain and switch it on for both `virtualeconomyindex.com` and `www.virtualeconomyindex.com`.
4. Change two passwords, because the old ones were in the repository history on 2026-12-16: the FTP password and the MySQL password. simply.com has one MySQL user for all databases in the suite, so the arbitrage application uses the same new password.
5. Write these down in your password manager, not in a chat: the FTP host, FTP user name and FTP password (control panel, Administration, Login details), and the MySQL user name and new password. The database itself already exists: `virtualeconomyindex_com_db` on `mysql46.unoeuro.com`. Do not create tables; the site does that itself.

**Acceptance.**
- [ ] The suite is ASP, HTTPS is on, both passwords are new.

**Out of scope.** DNS: the domain already points at the suite, so there is nothing to change.

### OWN-036 Put six values into GitHub

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:github-secrets
- Depends on: OWN-004
- Locks: none
- Owned paths: none
- Read first: `docs/tasks/OPS-operations.md` "Fixed names"

**Goal.** The publish workflow can upload to the suite and the site can open its database. Time: 10 minutes. Cost: 0.

**Steps.**
1. Open https://github.com/ThorDorf/virtualeconomyindex/settings/secrets/actions (repository, Settings, Secrets and variables, Actions).
2. Press "New repository secret" once for each line, with exactly this name:

| Name | Value |
|---|---|
| `FTP_HOST` | the FTP host from simply.com Login details |
| `FTP_USER` | the FTP user name |
| `FTP_PASSWORD` | the new FTP password |
| `DATABASE_USER` | the MySQL user name |
| `DATABASE_PASSWORD` | the new MySQL password |
| `OWNER_KEY` | a new long password you make up: at least 30 letters and digits, no symbols (it goes into a web address). Save it in your password manager. It opens your private pages `/owner/status` and `/owner/hosting-probe`, and it is the key in the scheduled URL of OWN-005 |

3. Do not paste any of these into a chat, an issue or a pull request. Agents never need to see them.

**Acceptance.**
- [ ] The six secrets are listed on that GitHub page.

**Out of scope.** Names starting with `ARBITRAGE_`; those belong to the arbitrage plan.

## When the site answers (week 1)

### OWN-005 Add the scheduled URL in simply.com

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:job-schedule
- Depends on: milestone:production-live, contract:JobScheduler
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` TECH-4

**Goal.** The site does its background work (fetching prices, daily index, sitemap) every 5 minutes. Shared hosting cannot keep a program running by itself, so simply.com's cron opens one web address every 5 minutes and the site does a short piece of work each time. Time: 5 minutes. Cost: 0.

**Steps.**
1. Control panel, Website, Cron jobs (the URL kind). Add: `https://virtualeconomyindex.com/jobs/run?key=<your OWNER_KEY>`, every 5 minutes. If 5 minutes is not offered, pick the shortest interval it allows and note it.
2. Open the same address in your browser once. You should see a few lines of plain text listing jobs. If you see "Not found", the key is wrong.
3. Tell the agent (or write in the go-live pull request) which interval you chose.

**Acceptance.**
- [ ] `/owner/status` shows a "last scheduled call" less than 10 minutes old.

**Out of scope.** Anything else in the control panel.

### OWN-014 Google Search Console

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:search-console
- Depends on: milestone:production-live
- Locks: none
- Owned paths: none
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 10.1

**Goal.** Google knows the site and reports how it is indexed. This is the only outside account needed at launch. Time: 15 minutes. Cost: 0.

**Steps.**
1. At https://search.google.com/search-console add a "Domain" property for `virtualeconomyindex.com`. Google shows a TXT record. In the simply.com control panel, DNS for the domain, add that TXT record, then press Verify in Google (it can take up to an hour).
2. When an agent tells you `https://virtualeconomyindex.com/sitemap.xml` exists, submit it under Sitemaps.
3. Add your Google account as owner only; no other users.

**Acceptance.**
- [ ] The property shows as verified and the sitemap as submitted.

**Out of scope.** BigQuery export and Bing Webmaster Tools (optional upgrades).

### OWN-012 Marketplace permission emails

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:marketplace-permission-emails
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` DATA-4 and DATA-6; `docs/08-data-sources-and-compliance.md` section 7

**Goal.** Each marketplace whose prices we show has been asked for permission. Launch does not wait for replies. Time: 45 minutes. Cost: 0.

**Steps.**
1. Send template 7.1 of `docs/08` from your existing simply.com mailbox to Skinport and White.market in week 1, and to each further marketplace in the week its connector goes live.
2. Note sent date and reply in the completion note table: marketplace, sent, reply, conditions.
3. A refusal: tell an agent to set `Connectors:<Name>:DisplayEnabled` to false in configuration the same day, and answer with template 7.3. No reply after 30 days: display continues within the published limits.
4. Do not write to Valve.

**Acceptance.**
- [ ] Every connector that is live has a "sent" date in the table.

**Out of scope.** Partnership and affiliate negotiation (phase 3).

## Phase 1

### OWN-035 Permission question for the second-vertical pilot

- Phase: 1
- Size: S
- Model: owner
- Provides: owner:pilot-source-permission
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 4.1; `docs/tasks/EXP-expansion.md` task EXP-041

**Goal.** Scryfall (Magic cards) has been asked whether our use of its bulk data is acceptable; the Old School RuneScape wiki is the fallback. Time: 20 minutes. Cost: 0.

**Steps.**
1. Read the terms page that EXP-041 recorded. Send template 7.2 of `docs/08` to Scryfall's contact address.
2. Record the reply in the completion note. A "no" switches the pilot to the fallback (EXP file, "Fallback").

**Acceptance.**
- [ ] The message is sent and the completion note has the date.

**Out of scope.** Building the pilot.

### OWN-019 Keyword research purchase (optional)

- Phase: 1
- Size: S
- Model: owner
- Provides: owner:keyword-research
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5 (VAL-E01); `docs/01-decisions.md` EVD-4

**Goal.** Measured search volumes replace guesses in the traffic model. Optional; nothing waits for it. Time: 1 hour. Cost: about 140 dollars for one month of a keyword tool.

**Steps.**
1. Buy one month of a keyword tool (Semrush or Ahrefs). Export the term lists named in VAL-E01 as CSV.
2. Put the CSV files in `docs/validation/VAL-E01/` through an agent, then cancel the subscription.

**Acceptance.**
- [ ] The exports exist and the subscription is cancelled.

**Out of scope.** Re-running the model (VAL).

### OWN-021 Recurring: weekly ten-minute check

- Phase: 1
- Size: S
- Model: owner
- Provides: none
- Depends on: OWN-014
- Locks: none
- Owned paths: none
- Read first: `docs/03-search-engine-optimisation-playbook.md` section 10.2

**Goal.** The owner sees every week whether the site is getting indexed and visited. Time: 10 minutes a week.

**Steps.**
1. Open `/owner/status` (jobs and connectors healthy?) and Search Console (pages indexed, impressions, clicks).
2. Tell an agent anything that looks broken. Open the next cohort if the playbook's rule says so.

**Acceptance.**
- [ ] Done each week; no record needed.

**Out of scope.** Dashboards.

## Phase 2: when the feature that needs it is being built

### OWN-009 CSFloat API key

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:csfloat-api-key
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 2.4

**Goal.** The CSFloat connector can run. Time: 5 minutes. Cost: 0.

**Steps.** Sign in to csfloat.com with Steam, open the profile's developer tab, create a key, and add it as a GitHub secret named `CONNECTORS__CSFLOAT__APIKEY` (same page as OWN-036; it reaches the site at the next publish). Send template 7.1 to CSFloat the same week (OWN-012).

**Acceptance.**
- [ ] The secret is on the GitHub secrets page.

**Out of scope.** The connector.

### OWN-010 DMarket API key pair

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:dmarket-api-key
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 2.5

**Goal.** The DMarket connector can run. Time: 10 minutes. Cost: 0.

**Steps.** Create a key pair in the DMarket account settings and add GitHub secrets `CONNECTORS__DMARKET__APIKEY` (the public key) and `CONNECTORS__DMARKET__APISECRET` (the secret key; same page as OWN-036). Send template 7.1 to DMarket the same week.

**Acceptance.**
- [ ] Both secrets are on the GitHub secrets page.

**Out of scope.** The connector.

### OWN-023 Transactional email provider

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:email-provider
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` PROD-9

**Goal.** The site can send sign-in links and alerts. Time: 20 minutes. Cost: 0 on the free tier (verify the limit).

**Steps.** Create a Resend account, add the domain, add the DNS records it shows at simply.com, wait for verification, create an API key and add it as a GitHub secret named `EMAIL__RESEND__APIKEY` (same page as OWN-036).

**Acceptance.**
- [ ] The domain is verified and the key is stored.

**Out of scope.** Newsletter tooling.

### OWN-024 Steam Web API key

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:steam-web-api-key
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 2.10, "Steam Web API key"

**Goal.** Steam sign-in and inventory import can run. Time: 5 minutes. Cost: 0.

**Steps.** At steamcommunity.com/dev/apikey register the domain `virtualeconomyindex.com` and add it as a GitHub secret named `STEAM__WEBAPIKEY` (same page as OWN-036).

**Acceptance.**
- [ ] The key is stored.

**Out of scope.** The features.

### OWN-011 Telegram bot token

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:telegram-bot-token
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 5

**Goal.** The Telegram alert channel and bot can run. Time: 5 minutes. Cost: 0.

**Steps.** In Telegram, talk to @BotFather, create the bot, and add it as a GitHub secret named `TELEGRAM__BOTTOKEN` (same page as OWN-036).

**Acceptance.**
- [ ] The token is stored.

**Out of scope.** The bot's code.

### OWN-026 Discord application

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:discord-application
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 5

**Goal.** The Discord bot and alert channel can run. Time: 10 minutes. Cost: 0.

**Steps.** At discord.com/developers create an application with a bot; add GitHub secrets `DISCORD__APPLICATIONIDENTIFIER`, `DISCORD__PUBLICKEY` and `DISCORD__BOTTOKEN` (same page as OWN-036).

**Acceptance.**
- [ ] The values are stored.

**Out of scope.** A community server (only if the growth playbook's measurement says so).

### OWN-013 Social media accounts

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:social-accounts
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 5

**Goal.** Automated posts have somewhere to go. Time: 20 minutes. Cost: 0, unless X charges for posting through its programming interface (verify).

**Steps.** Create accounts named after the site on Bluesky and X, and a Telegram channel. Create the posting credentials each platform requires and add them as GitHub secrets (same page as OWN-036), named like the configuration keys in upper case with `__` for `:`, as listed in `docs/06-architecture.md` section 8 (`Distribution:*`).

**Acceptance.**
- [ ] Each account exists and its credentials are stored.

**Out of scope.** Writing posts.

## Phase 3: before money changes hands

### OWN-025 Google sign-in credentials

- Phase: 3
- Size: S
- Model: owner
- Provides: owner:google-sign-in-credentials
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` TECH-11

**Goal.** Google sign-in can run. Time: 15 minutes. Cost: 0.

**Steps.** In Google Cloud console create an OAuth client of type web application with the redirect address `https://virtualeconomyindex.com/signin-google`; add GitHub secrets `AUTHENTICATION__GOOGLE__CLIENTID` and `AUTHENTICATION__GOOGLE__CLIENTSECRET` (same page as OWN-036).

**Acceptance.**
- [ ] The values are stored.

**Out of scope.** The feature.

### OWN-017 Business registration and accountant

- Phase: 3
- Size: S
- Model: owner
- Provides: owner:business-registration
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` section 9

**Goal.** There is a legal entity that can receive money. Time: 1 to 2 hours. Cost: depends on the form chosen.

**Steps.** Decide with an accountant between a sole proprietorship and a company, register it at virk.dk, and note the registration number in the completion note.

**Acceptance.**
- [ ] The registration number is recorded.

**Out of scope.** Value added tax filing (handled by the merchant of record for subscriptions).

### OWN-018 Legal review

- Phase: 3
- Size: S
- Model: owner
- Provides: owner:legal-review
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 11

**Goal.** The legal pages and the main risks have been read by a lawyer before the site charges money or shows advertising. Time: 1 to 2 hours plus the lawyer's time. Cost: a fixed-price review, verify the quote.

**Steps.** Send the legal pages from `content/legal/` and the questions in section 11 of `docs/08` to a lawyer. Record the answers in the completion note and ask an agent to apply them.

**Acceptance.**
- [ ] The answers are recorded.

**Out of scope.** Writing the pages (CNT).

### OWN-022 Payment provider account

- Phase: 3
- Size: S
- Model: owner
- Provides: owner:payment-provider-account
- Depends on: OWN-017
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` section 7

**Goal.** Subscriptions can be sold. Time: 30 minutes plus the provider's review. Cost: per-transaction fees only.

**Steps.** Open a Polar account (Paddle if Polar refuses), complete the business verification, create the products and prices of `docs/01-decisions.md` MON-2, and add the sandbox and live keys as GitHub secrets named `BILLING__…` as listed in `docs/06-architecture.md` section 8 (same page as OWN-036).

**Acceptance.**
- [ ] Sandbox and live keys are stored.

**Out of scope.** The integration.

### OWN-030 Consent platform

- Phase: 3
- Size: S
- Model: owner
- Provides: owner:consent-platform
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` section 4

**Goal.** Visitors in Europe can give or refuse consent before any advertising loads. Time: 20 minutes. Cost: 0.

**Steps.** In Google AdSense, Privacy and messaging, create a European regulations message for the site (CookieYes if that is not available), and give an agent the snippet identifiers.

**Acceptance.**
- [ ] The message is published.

**Out of scope.** The integration.

### OWN-029 Google AdSense application

- Phase: 3
- Size: S
- Model: owner
- Provides: owner:adsense-application
- Depends on: OWN-030
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` section 3

**Goal.** Advertising can be shown once traffic justifies it. Time: 20 minutes plus review. Cost: 0.

**Steps.** Apply at adsense.google.com with the site; block the advertiser categories listed in `docs/05` section 1; give an agent the publisher identifier for `ads.txt`.

**Acceptance.**
- [ ] The site is approved and the identifier is handed over.

**Out of scope.** Other networks.

### OWN-020 Join public affiliate programmes

- Phase: 3
- Size: S
- Model: owner
- Provides: none
- Depends on: OWN-017
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` section 5

**Goal.** Outbound marketplace links can earn a commission. Time: 1 hour. Cost: 0.

**Steps.** Join the public programmes listed in `docs/05` section 5.1 and give an agent each referral code for `Marketplaces:<Name>:AffiliateUrlTemplate`.

**Acceptance.**
- [ ] Codes are handed over.

**Out of scope.** Featured-placement deals.

### OWN-028 Browser extension store accounts

- Phase: 3
- Size: S
- Model: owner
- Provides: owner:browser-extension-store-accounts
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 8

**Goal.** The extension can be published. Time: 20 minutes. Cost: a one-time Chrome Web Store fee of about 5 dollars (verify).

**Steps.** Register a Chrome Web Store developer account and a Firefox add-ons account; submit the package GRO prepares.

**Acceptance.**
- [ ] Both accounts exist.

**Out of scope.** The extension.

## Phases 4 and 5

### OWN-032 Native-speaking reviewers for phase 4 languages

- Phase: 4
- Size: S
- Model: owner
- Provides: none
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 4 and template 7.2; `docs/tasks/EXP-expansion.md` tasks that depend on this one

**Goal.** Each language of phase 4 has a native-speaking reviewer. Time: 1 hour. Cost: about 100 euro per language per review. (Split on 2026-12-20: the RuneScape wiki message was covered by the owner's approval of all sources on 2026-12-18, `done/OWN-012.md`; the Battle.net developer client moved to OWN-037 in phase 2, where EXP-014 needs it.)

**Steps.**
1. For each language of phase 4, find one native-speaking reviewer, paid per job.
2. Record the results in the completion note.

**Acceptance.**
- [ ] Messages are sent and results recorded.

**Out of scope.** The connectors.

### OWN-034 Permission messages for phase 5 economies

- Phase: 5
- Size: S
- Model: owner
- Provides: none
- Depends on: OWN-032
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 4; `docs/tasks/EXP-expansion.md` tasks that depend on this one

**Goal.** The sources of phase 5 have been asked. Time: 1 hour. Cost: 0.

**Steps.** Send template 7.2 to each phase 5 source marked "ask first" in `docs/08` section 4 and record the results in a table in the completion note: source, sent, reply, result. A "no" blocks the matching EXP build task.

**Acceptance.**
- [ ] Every "ask first" source has a sent date.

**Out of scope.** The connectors.

### OWN-037 Battle.net developer client

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:blizzard-client
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/tasks/EXP-expansion.md` task EXP-014

**Goal.** The WoW Token connector (EXP-014) can authenticate, so the game-currency board in phase 2 is not held back by a phase 4 task. Time: 10 minutes. Cost: 0.

**Steps.**
1. Sign in at https://develop.battle.net with a Battle.net account, open "API Access" and create a client (name `virtualeconomyindex`, no redirect address needed).
2. Add the client identifier and secret as GitHub secrets `CONNECTORS__BLIZZARDGAMEDATA__APIKEY` and `CONNECTORS__BLIZZARDGAMEDATA__APISECRET` (same page as OWN-036).
3. Tell the agent it is done.

**Acceptance.**
- [ ] Both secrets exist.

**Out of scope.** The connector (EXP-014).
