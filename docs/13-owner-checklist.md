# Owner checklist

> **Minimal first (decision MIN-1).** Nothing is set up before the feature that needs it is being built. Before launch you do four things, in under an hour. Everything else comes when its phase arrives, and an agent will tell you when.

Details for each line are in `docs/tasks/OWN-owner-actions.md`.

## Before the first agent starts (under one hour)

- [ ] **OWN-004** Server and deploy access: use the arbitrage server (or order the smallest 2-core, 4 GB plan), install Docker, add the GitHub secrets `DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_SSH_KEY`, `OWNER_KEY`. 15 to 30 minutes. 0 to 10 euro a month.
- [ ] **OWN-036** Site database: create a new MySQL database and user at simply.com, test it from the server, add the secret `DATABASE_CONNECTION_STRING`. 10 minutes. Free.
- [ ] **OWN-005** DNS: two A records (`@`, `www`) at simply.com pointing at the server. 5 minutes. Free.
- [ ] Merge the planning pull request.

## When the site answers (week 1)

- [ ] **OWN-014** Google Search Console: verify the domain with a TXT record, submit `/sitemap.xml`. 15 minutes. Free.
- [ ] **OWN-012** Permission emails to Skinport and White.market from your existing mailbox. 30 minutes. Launch does not wait for replies.

## From launch

- [ ] **OWN-021** Ten minutes a week: `/owner/status` and Search Console. Tell an agent what looks wrong.
- [ ] **OWN-035** (phase 1) One email to Scryfall about the card pilot. 20 minutes.
- [ ] **OWN-019** (optional) One month of a keyword tool, about 140 dollars, for real search volumes.

## Later, only when an agent reaches the feature

| Phase | Action | Time | Cost |
|---|---|---|---|
| 2 | CSFloat key (OWN-009), DMarket key pair (OWN-010) | 15 minutes | Free |
| 2 | Resend for sign-in and alert email (OWN-023) | 20 minutes | Free tier |
| 2 | Steam Web API key (OWN-024) | 5 minutes | Free |
| 2 | Telegram bot (OWN-011), Discord application (OWN-026), social accounts (OWN-013) | 35 minutes | Free (verify X) |
| 3 | Business registration (OWN-017), legal review (OWN-018) | A few hours | Accountant and lawyer fees |
| 3 | Payment provider (OWN-022), consent message (OWN-030), AdSense (OWN-029), affiliate programmes (OWN-020) | About 2 hours | Fees per sale only |
| 3 | Google sign-in (OWN-025), extension store accounts (OWN-028) | 35 minutes | About 5 dollars once |
| 4 and 5 | Permission messages for new economies (OWN-032, OWN-034) | 1 hour each | Free |

## Running cost

| Phase | Monthly cost |
|---|---|
| 0 to 2 | The server (shared with arbitrage, 0 to 10 euro) plus the simply.com plan you already pay for |
| 3 | The same, plus payment fees per sale |

## Decisions still open for you

1. Confirm the minimal setup in `docs/01-decisions.md` section 0 and section 3.
2. Whether the Steam Community Market crawl stays on (grey area, DATA-4; it has a switch).
3. Prices and the split between Free, Plus and Pro (MON-1, MON-2) before phase 3.
