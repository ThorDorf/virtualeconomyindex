# OWN - Owner actions

This file lists everything that only the owner (one developer in Denmark) can do: open accounts, pay for things, create keys, send emails and make legal choices. No coding agent can do these tasks, and several agent tasks wait for them. Each task says what to click, what to enter, how long it takes, what it costs, what to hand back to the agents and how to confirm that it worked. The same actions appear as one tick-off list in `docs/13-owner-checklist.md`.

Rules for every task in this file:

- **Secrets never pass through an agent.** Never paste a key, password or token into a chat with an agent, a pull request, an issue or a file in the repository. A secret goes to exactly one of two places: a GitHub Actions repository secret, or an environment file on the server (`/opt/virtualeconomyindex/production.env` and `/opt/virtualeconomyindex/staging.env`, readable by root only). The secret names below are the names in `docs/06-architecture.md` section 9.5. "Send back to the agents" means: store the secret under the stated name, then write the completion note without the value.
- **Keep one password manager entry per account**, with the sign-in email, the recovery codes and every key created. Turn on two-factor authentication on every account that offers it.
- **Use one sign-in address for all accounts**: `hello@virtualeconomyindex.com` once task OWN-002 is done (GitHub and simply.com keep the addresses they already have).
- **"Verify the current screen wording"** means that the research did not see the screen. Follow the intent of the step, and note the real wording in the completion note so this file can be corrected.
- **Completion note.** When a task is done, add `docs/tasks/done/<TASK-ID>.md` in the format of `docs/tasks/README.md` (ask any agent to create the file from your dictated facts). Put every confirmed "Verify" fact in its "Verified facts" line.
- The interface texts of third parties change. No step below was tested by clicking; steps were written from the specification documents and the research reports.

Task order is the order in which the owner should act. Recurring routines are tasks too; their acceptance is the first completed run, and they then repeat at the stated rhythm.

## Task list

| Identifier | Title | Phase | Provides |
|---|---|---|---|
| OWN-001 | GitHub repository settings | 0 | `owner:github-settings` |
| OWN-002 | Mailboxes at simply.com | 0 | `owner:mailboxes` |
| OWN-003 | Cloudflare account and zone | 0 | `owner:cloudflare-account` |
| OWN-004 | Choose and order the server | 0 | `owner:server-ordered` |
| OWN-005 | Move DNS to Cloudflare and create the records | 0 | `owner:dns-moved` |
| OWN-006 | Cloudflare R2 bucket for backups | 0 | `owner:r2-bucket` |
| OWN-007 | Sentry account | 0 | `owner:sentry-account` |
| OWN-008 | Grafana Cloud account | 0 | `owner:grafana-account` |
| OWN-009 | CSFloat account and API key | 0 | `owner:csfloat-api-key` |
| OWN-010 | DMarket account and API key pair | 0 | `owner:dmarket-api-key` |
| OWN-011 | Telegram bots and bot tokens | 0 | `owner:telegram-bot-token` |
| OWN-012 | Marketplace permission emails | 0 | `owner:marketplace-permission-emails` |
| OWN-013 | Reserve social and community account names | 0 | `owner:social-accounts` |
| OWN-014 | Google Search Console and BigQuery bulk export | 0 | `owner:search-console` |
| OWN-015 | Bing Webmaster Tools | 0 | `owner:bing-webmaster` |
| OWN-016 | Recurring: community participation | 0 | none |
| OWN-017 | Business registration and accountant questions | 1 | `owner:business-registration` |
| OWN-018 | Legal review and questions for a lawyer and the gambling authority | 1 | `owner:legal-review` |
| OWN-019 | Keyword research purchase | 0 | `owner:keyword-research` |
| OWN-020 | Join the public affiliate programmes | 1 | none |
| OWN-021 | Recurring: weekly indexation check | 1 | none |
| OWN-022 | Payment provider account (merchant of record) | 2 | `owner:payment-provider-account` |
| OWN-023 | Transactional email provider | 2 | `owner:email-provider` |
| OWN-024 | Steam Web API key | 2 | `owner:steam-web-api-key` |
| OWN-025 | Google sign-in credentials | 2 | `owner:google-sign-in-credentials` |
| OWN-026 | Discord application and server | 2 | `owner:discord-application` |
| OWN-027 | Recurring: weekly growth dashboard | 2 | none |
| OWN-028 | Browser extension store accounts | 3 | `owner:browser-extension-store-accounts` |
| OWN-029 | Google AdSense application | 3 | `owner:adsense-application` |
| OWN-030 | Consent management platform | 3 | `owner:consent-platform` |
| OWN-031 | Recurring: monthly compliance and money routine | 3 | none |
| OWN-032 | Expansion accounts and permission messages for phase 4 | 3 | none |
| OWN-033 | simply.com renewal decision | 4 | none |
| OWN-034 | Expansion accounts and permission messages for phase 5 | 4 | none |
| OWN-035 | Permission questions for the second-vertical pilot | 1 | `owner:pilot-source-permission` |

## Before any agent starts (day 1)

### OWN-001 GitHub repository settings

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:github-settings
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` decisions REPO-2 and HOST-5; `docs/06-architecture.md` sections 9.4 and 9.5

**Goal.** The GitHub repository exists with the settings the agents and the delivery workflows rely on: nobody pushes to `main` directly, pull requests need a passing check, and workflows may publish container images. Time: 30 minutes. Cost: 0 (free plan; verify that the free plan still allows branch protection on a private repository, otherwise make the repository public or accept an unprotected `main` until launch).

**Steps.**
1. Sign in to github.com. Create the repository that holds this folder if it does not exist yet (private is fine), and push the planning documents to `main` once. This is the only direct push to `main`.
2. Open the repository, then Settings. Verify the current screen wording for every item below.
3. General: set the default branch to `main`. Under pull requests, allow squash merging, turn on "Automatically delete head branches", and turn on "Allow auto-merge".
4. Branches (or Rules, then Rulesets): add a rule for `main` with: require a pull request before merging; require status checks to pass; block force pushes; block deletion. Leave the list of required checks empty for now. After the first foundation pull request has created the workflow `site-pull-request.yaml`, return here and select its check as required.
5. Actions, then General: allow GitHub Actions to run; set "Workflow permissions" to "Read and write permissions" so workflows can push images to the GitHub Container Registry.
6. Code security: turn on Dependabot alerts and secret scanning with push protection where the plan offers them.
7. Secrets and variables, then Actions: do not add anything yet. Task OWN-004 adds `DEPLOY_SSH_PRIVATE_KEY`, `DEPLOY_HOST` and `DEPLOY_USER` here.
8. Environments: create two environments named `staging` and `production`. On `production`, add yourself as a required reviewer if the plan offers it (verify that this is available on your plan; if not, skip it, because production deploys only on a version tag that you create).
9. Decide how agents get access: the agents work through your own GitHub sign-in in Claude Code. Do not create personal access tokens for them unless the runbook `docs/12-agent-runbook.md` asks for one.
10. Send back to the agents: the repository address in the form `<owner>/<repository>` (not a secret), written in the completion note. The workflows use it in image names `ghcr.io/<owner>/virtualeconomyindex-web`.

**Acceptance.**
- [ ] A test push to `main` from the command line is rejected, and a pull request can be opened.
- [ ] Settings, Actions, General shows read and write workflow permissions.
- [ ] Environments `staging` and `production` exist.
- [ ] `docs/tasks/done/OWN-001.md` names the repository address.

**Out of scope.** Writing workflow files (workstreams FND and OPS). Adding deploy secrets (OWN-004).

### OWN-002 Mailboxes at simply.com

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:mailboxes
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 1.2 rule 1, section 7 first paragraph, section 8.4 and section 12; `docs/research/04-stack-and-hosting.md` section 1

**Goal.** The addresses that the site publishes and the owner writes from exist and are read. The ingestion User-Agent names `data@virtualeconomyindex.com`, so this must exist before the first connector runs. Time: 30 minutes. Cost: 0 (mailboxes are included in the simply.com plan: unlimited accounts, 8 GB each).

**Steps.**
1. Sign in to the simply.com control panel and open the email section of `virtualeconomyindex.com`. Verify the current screen wording.
2. Create one real mailbox, `hello@virtualeconomyindex.com`, with a long random password stored in the password manager.
3. Create these addresses. Use aliases or forwards to `hello@` if simply.com offers them, otherwise separate mailboxes. You must be able to **send from** `partnerships@`, so that one must be a real mailbox or a sending identity.

| Address | Required by | Used for |
|---|---|---|
| `hello@virtualeconomyindex.com` | this file | Account sign-ups, general contact, `ACME_EMAIL` |
| `data@virtualeconomyindex.com` | `docs/08` sections 1.2 and 10.7 | Contact in the crawler User-Agent; removal requests |
| `partnerships@virtualeconomyindex.com` | `docs/08` section 7 | Sending the marketplace emails of OWN-012 |
| `privacy@virtualeconomyindex.com` | `docs/08` section 8.4 | Data protection requests; answer within one month |
| `press@virtualeconomyindex.com` | press page (proposed here; confirm against `docs/04` section 3.4) | Journalists |
| `dmarc@virtualeconomyindex.com` | research report section 1 | DMARC reports |

4. Open the DNS section at simply.com and copy every mail-related record exactly into a note: all `MX` records with priorities, the `TXT` record that starts with `v=spf1`, and every DKIM record (a `TXT` or `CNAME` whose name contains `_domainkey`). Task OWN-005 recreates them at Cloudflare. If no DKIM record is shown, look for a "DKIM" switch in the email settings and turn it on first.
5. Add the mailboxes to your mail program or set forwarding to an inbox you read daily.
6. Send back to the agents: nothing secret. Write in the completion note which addresses exist, so content tasks print only real addresses.

**Acceptance.**
- [ ] A message sent from an outside account to each of the six addresses arrives.
- [ ] A message sent from `partnerships@virtualeconomyindex.com` to an outside Gmail account arrives, and "Show original" in Gmail reports SPF and DKIM as passed.
- [ ] The note with the MX, SPF and DKIM records exists.

**Out of scope.** The sending subdomain for automated email (OWN-023). Moving DNS (OWN-005).

### OWN-003 Cloudflare account and zone

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:cloudflare-account
- Depends on: OWN-002
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` decisions HOST-2 and HOST-3; `docs/06-architecture.md` sections 3.5, 9.3 and 9.5

**Goal.** A Cloudflare account on the free plan holds the zone `virtualeconomyindex.com`, and the API tokens the server needs exist. Time: 30 minutes. Cost: 0.

**Steps.**
1. Create an account at cloudflare.com with `hello@virtualeconomyindex.com`. Turn on two-factor authentication.
2. Add a site (domain) `virtualeconomyindex.com` and choose the **Free** plan. Verify the current screen wording.
3. Cloudflare scans the existing DNS records and then shows two name servers assigned to the zone. Write both down. Do **not** change name servers yet; that is OWN-005.
4. Note the **Zone ID** shown on the zone's overview page. It is stored as `Cloudflare__ZoneIdentifier`.
5. Create two API tokens (profile, then API Tokens, then Create Token; verify the wording), each restricted to the zone `virtualeconomyindex.com`:

| Token name | Permission | Stored as (server environment file) | Used by |
|---|---|---|---|
| `caddy-dns-challenge` | Zone, DNS, Edit | `CLOUDFLARE_DNS_API_TOKEN` | Caddy certificate issue by DNS challenge |
| `site-cache-purge` | Zone, Cache Purge, Purge | `Cloudflare__ApiToken` | `CacheInvalidationJob` and the deploy script |

6. Store both tokens and the zone identifier in the password manager. They go into the server environment files in OWN-004 step 9.
7. Do not create cache rules, firewall rules or Web Analytics by hand. An operations task does this from a written specification, and will ask you to click what it cannot do through the API.
8. Send back to the agents: nothing until OWN-004; the completion note states that both tokens exist.

**Acceptance.**
- [ ] The zone `virtualeconomyindex.com` is listed in the account on the Free plan (status "pending name server update" is expected).
- [ ] Each token passes the "verify token" command that Cloudflare shows after creating it.
- [ ] Zone identifier and both tokens are in the password manager.

**Out of scope.** Name server change and DNS records (OWN-005). R2 (OWN-006). Cache and firewall rules (workstream OPS).

### OWN-004 Choose and order the server

- Phase: 0
- Size: M
- Model: owner
- Provides: owner:server-ordered
- Depends on: OWN-001, OWN-003
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` decision HOST-1; `docs/research/04-stack-and-hosting.md` section 2; `docs/06-architecture.md` sections 9.2, 9.5 and 11

**Goal.** One Linux virtual private server in the European Union is running, reachable by SSH with a deploy key, and the base secrets are in place. Decision HOST-1 sets the minimum: 4 virtual cores, 8 GB memory, 160 GB NVMe storage, budget 10 to 25 euro per month. Time: 60 to 90 minutes. Cost: 10 to 25 euro per month (plan on 24).

**Steps.**
1. Choose the provider. Prices and availability below come from the research report of late 2026 and changed twice that year: **verify current price and availability** on each order form on the day. Use an x86-64 plan (not Arm) unless a foundation task has confirmed that the container images are built for Arm.

| Candidate (verify current price and availability) | Cores / memory / disk | Research price per month | Meets HOST-1 minimum? | Note |
|---|---|---|---|---|
| Hetzner CX43 | 8 / 16 GB / 160 GB | 15.99 euro | Yes | Was not orderable in September and October 2026 |
| Hetzner CX33 plus an 80 GB volume | 4 / 8 GB / 80 GB + 80 GB | 8.49 euro + about 4.60 euro | Yes, with the volume | Was not orderable; the volume is network storage, slower than local NVMe: put backups and logs on it, not MySQL |
| Hetzner CPX32 | 4 / 8 GB / 160 GB | 35.49 euro | Yes | Orderable, but above the HOST-1 budget |
| Hetzner CPX22 | 2 / 4 GB / 80 GB | 19.49 euro | No | The research report's launch suggestion; too small under HOST-1 |
| Hetzner CAX31 (Arm) | 8 / 16 GB / 160 GB | 20.99 euro | Yes, if Arm images are confirmed | Was not orderable |
| netcup VPS 2000 | 8 / 16 GB / disk: verify | 22.89 euro including value added tax, 24-month term | Verify the disk size | Long term commitment |
| OVHcloud VPS-2 | 4 / 8 GB / 75 GB NVMe | from 8.50 dollars | Only with added storage: verify the option and price | |
| Contabo Cloud VPS 4 | 4 / 8 GB / 100 GB | 5.24 euro including value added tax, 24-month term | No (disk); known for slow, oversubscribed disks | Not recommended for a database |

   Selection rule: take the first row, from the top, that is orderable today, meets the minimum and costs at most 25 euro per month including the IPv4 address. If none qualifies, order Hetzner CPX32 and record the budget overrun in the completion note so decision HOST-1 can be corrected.
2. Add-ons: one IPv4 address (Hetzner: about 0.50 euro) and IPv6. Do not buy the provider's backup add-on; backups go to R2 (decision HOST-6). Location: Germany or Finland (or another European Union location of the chosen provider).
3. On your own computer create two key pairs:
   - Your personal key (skip if you have one): `ssh-keygen -t ed25519 -C "owner"`.
   - The deploy key, with no passphrase: `ssh-keygen -t ed25519 -f ~/.ssh/virtualeconomyindex-deploy -C "github-actions-deploy" -N ""`.
4. Order the server with the image **Ubuntu 24.04 LTS** (verify that it is still the newest long-term support release offered) and your personal public key. Name it `virtualeconomyindex-1`.
5. Accept the provider's data processing agreement in its console (needed for `docs/08` section 12). Verify the current screen wording.
6. Note the IPv4 and IPv6 addresses. They are `<SERVER_IPV4>` and `<SERVER_IPV6>` in OWN-005.
7. Sign in as root and create the deploy user:
   ```bash
   adduser --disabled-password --gecos "" deploy
   mkdir -p /home/deploy/.ssh /opt/virtualeconomyindex
   # paste the content of ~/.ssh/virtualeconomyindex-deploy.pub into the next file
   nano /home/deploy/.ssh/authorized_keys
   chown -R deploy:deploy /home/deploy/.ssh && chmod 700 /home/deploy/.ssh && chmod 600 /home/deploy/.ssh/authorized_keys
   ```
   Everything else on the server (Docker, firewall that admits only Cloudflare address ranges on ports 80 and 443, SSH hardening, adding `deploy` to the `docker` group) is done by the operations bootstrap script. Run that script when the operations task hands it over.
8. In GitHub, Settings, Secrets and variables, Actions, add three repository secrets:

| Secret name | Value |
|---|---|
| `DEPLOY_SSH_PRIVATE_KEY` | The whole content of `~/.ssh/virtualeconomyindex-deploy` |
| `DEPLOY_HOST` | `<SERVER_IPV4>` |
| `DEPLOY_USER` | `deploy` |

9. Generate the base secrets in the password manager (random, at least 32 characters, letters and digits only so no escaping is needed) and write them into `/opt/virtualeconomyindex/production.env` on the server, one `NAME=value` per line, then `chmod 600` and owner root. The operations task supplies the full template; the names you can fill today are:

| Name | Value |
|---|---|
| `MYSQL_ROOT_PASSWORD` | random |
| `MYSQL_APPLICATION_PASSWORD` | random |
| `MYSQL_STAGING_PASSWORD` | random |
| `ConnectionStrings__VirtualEconomyIndex` | written by the operations template from `MYSQL_APPLICATION_PASSWORD`; must include `AllowLoadLocalInfile=true` |
| `BACKUP_ENCRYPTION_PASSPHRASE` | random; **also keep a copy outside the server and outside the password manager's only device**, because without it no backup can be restored |
| `STAGING_USER` | `staging` |
| `STAGING_PASSWORD_HASH` | produced by `caddy hash-password` from a random password; the operations task gives the exact command |
| `ACME_EMAIL` | `hello@virtualeconomyindex.com` |
| `CLOUDFLARE_DNS_API_TOKEN`, `Cloudflare__ApiToken`, `Cloudflare__ZoneIdentifier` | from OWN-003 |

10. Send back to the agents: the three GitHub secrets exist; the server addresses (not secret) and the provider and plan name in the completion note.

**Acceptance.**
- [ ] `ssh -i ~/.ssh/virtualeconomyindex-deploy deploy@<SERVER_IPV4> "echo ok"` prints `ok`.
- [ ] On the server, `nproc` prints 4 or more, `free -g` shows 8 GB or close to it, and `df -h` shows 160 GB or more in total across the disk and any volume.
- [ ] The three GitHub secrets are listed.
- [ ] `/opt/virtualeconomyindex/production.env` exists with mode 600.
- [ ] The completion note records provider, plan, monthly price, and the date the price was read.

**Out of scope.** Installing Docker, the firewall, Compose files, Caddy (workstream OPS). The arbitrage container (its own plan).

### OWN-005 Move DNS to Cloudflare and create the records

- Phase: 0
- Size: M
- Model: owner
- Provides: owner:dns-moved
- Depends on: OWN-002, OWN-003, OWN-004
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` decisions HOST-2, HOST-3 and HOST-4; `docs/research/04-stack-and-hosting.md` section 1

**Goal.** Cloudflare answers DNS for `virtualeconomyindex.com`, every hostname of decision HOST-4 points at the server through the Cloudflare proxy, and mail still works. Time: 45 minutes of work, then up to 24 hours of waiting. Cost: 0.

**Steps.**
1. **Fact to verify first:** does simply.com allow external name servers on a domain it registers? The research believes yes but could not confirm it. Sign in to simply.com, open the domain `virtualeconomyindex.com` and look for a name server setting. Verify the current screen wording. If the setting is missing, ask simply.com support in writing.
2. In Cloudflare, open the zone, DNS, Records. Delete records that the scan imported and that point at the simply.com web space (`A`, `AAAA` or `CNAME` for the root and `www`). Keep and check the mail records against your note from OWN-002.
3. Create these records.

| Type | Name | Content | Proxy status | Purpose |
|---|---|---|---|---|
| `A` | `@` | `<SERVER_IPV4>` | Proxied | Public site |
| `AAAA` | `@` | `<SERVER_IPV6>` | Proxied | Public site (omit if the server has no IPv6) |
| `CNAME` | `www` | `virtualeconomyindex.com` | Proxied | Redirects to the root with status 301 at the server |
| `A` | `api` | `<SERVER_IPV4>` | Proxied | Public data API |
| `A` | `staging` | `<SERVER_IPV4>` | Proxied | Staging site |
| `A` | `arbitrage` | `<SERVER_IPV4>` | As the CS Arbitrage plan states | Create only when that plan asks for it |
| `MX` | `@` | exactly as noted from simply.com, with the same priorities | DNS only | Mailboxes |
| `TXT` | `@` | the `v=spf1 ...` value noted from simply.com | DNS only | Mail sender policy |
| `TXT` or `CNAME` | the `..._domainkey` name noted from simply.com | as noted | DNS only | DKIM for the mailboxes |
| `TXT` | `_dmarc` | `v=DMARC1; p=none; rua=mailto:dmarc@virtualeconomyindex.com` | DNS only | DMARC in report-only mode; tightened in OWN-023 |

4. In Cloudflare, SSL/TLS, set the encryption mode to **Full (strict)**. Verify the current screen wording.
5. At simply.com replace the name servers with the two that Cloudflare assigned in OWN-003. If simply.com has DNSSEC switched on for the domain, switch it off there first and wait a day (a stale DS record breaks the domain), then enable DNSSEC in Cloudflare afterwards and enter the DS record at simply.com if it accepts one.
6. Wait for the Cloudflare email "virtualeconomyindex.com is now active".
7. **Fallback when simply.com does not allow external name servers** (decision HOST-3), in this order:
   1. Keep DNS at simply.com and create the same `A`, `AAAA` and `CNAME` records there, pointing at the server directly. The site then runs without the Cloudflare cache and firewall, and Caddy obtains certificates by the HTTP challenge instead of the DNS challenge. Tell the operations agent, because the origin firewall rule and the Caddyfile differ.
   2. The partial (CNAME) method named in HOST-3 is believed to need a paid Cloudflare plan. Verify on Cloudflare's plan page before choosing it.
   3. Transfer the domain registration to a registrar that allows external name servers (a `.com` transfer costs about one year's renewal; verify) and keep only mailboxes at simply.com, or move the mailboxes as well (see OWN-033).
   Record the path taken in the completion note; it changes decision HOST-3.
8. Send back to the agents: "DNS is active at Cloudflare" or the fallback taken, in the completion note.

**Acceptance.**
- [ ] `dig +short NS virtualeconomyindex.com` prints the two Cloudflare name servers.
- [ ] `dig +short virtualeconomyindex.com`, `api.virtualeconomyindex.com` and `staging.virtualeconomyindex.com` print Cloudflare addresses, not `<SERVER_IPV4>`.
- [ ] `dig +short MX virtualeconomyindex.com` prints the simply.com mail hosts, and a test message to `hello@virtualeconomyindex.com` still arrives.
- [ ] The Cloudflare zone status is "Active".

**Out of scope.** Cache rules, firewall rules, Web Analytics, origin certificates (workstream OPS). Records for the email provider (OWN-023) and for Search Console (OWN-014).

### OWN-006 Cloudflare R2 bucket for backups

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:r2-bucket
- Depends on: OWN-003, OWN-004
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` decision HOST-6; `docs/06-architecture.md` sections 9.5 and 9.6

**Goal.** An object storage bucket exists for the nightly encrypted database dumps and the shipped access logs, with credentials limited to that bucket. Time: 20 minutes. Cost: 0 up to 10 GB; expect to pass the free 10 GB within months and then pay about 0.015 dollars per GB per month (verify). A payment card must be added to activate R2 (verify).

**Steps.**
1. In the Cloudflare dashboard open R2 and activate it (this asks for a payment method). Verify the current screen wording.
2. Create a bucket named `virtualeconomyindex-backups`. Choose the European Union jurisdiction or location hint if offered (verify the option name). Leave public access off.
3. Create an R2 API token with "Object Read and Write" permission limited to this one bucket.
4. Write these into `/opt/virtualeconomyindex/production.env` on the server and into the password manager:

| Name | Value |
|---|---|
| `R2_ACCESS_KEY_IDENTIFIER` | the access key identifier shown once |
| `R2_SECRET_ACCESS_KEY` | the secret access key shown once |
| `R2_ENDPOINT` | the S3 endpoint shown for the account, in the form `https://<account-identifier>.r2.cloudflarestorage.com` (the European Union jurisdiction uses a different host: copy what the screen shows) |
| `R2_BUCKET_NAME` | `virtualeconomyindex-backups` |

5. Confirm that `BACKUP_ENCRYPTION_PASSPHRASE` from OWN-004 exists in the same file and in a second safe place.
6. Send back to the agents: "R2 values are in the production environment file", in the completion note.

**Acceptance.**
- [ ] The bucket is listed in R2 with public access off.
- [ ] The four names exist in the environment file (`grep -c '^R2_' /opt/virtualeconomyindex/production.env` prints 4).
- [ ] After the operations backup task is deployed: an object appears under `daily/` the next morning.

**Out of scope.** The backup script and restore test (workstream OPS, `operations:backups`).

### OWN-007 Sentry account

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:sentry-account
- Depends on: OWN-002
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` decision HOST-7; `docs/06-architecture.md` section 9.5; `docs/08-data-sources-and-compliance.md` section 8.5

**Goal.** Exceptions from the site, the API and the worker can be sent to Sentry on its free tier. Time: 15 minutes. Cost: 0 (verify the current free-tier limits).

**Steps.**
1. Create an account at sentry.io with `hello@virtualeconomyindex.com`. When asked for the data storage location choose the **European Union** region (verify that the choice is offered; it cannot be changed later).
2. Create an organisation named `virtualeconomyindex` and one project of type ASP.NET Core named `virtualeconomyindex`. One project is enough: the three hosts tag their events with their service name.
3. Copy the DSN shown in the project's client key settings. Verify the current screen wording.
4. Write `Sentry__Dsn=<the DSN>` into `/opt/virtualeconomyindex/production.env` and `/opt/virtualeconomyindex/staging.env`.
5. Accept the data processing agreement in the organisation's legal or compliance settings (needed for `docs/08` section 12).
6. In the project's security and privacy settings, turn on the data scrubber and "prevent storing of IP addresses".
7. Send back to the agents: "`Sentry__Dsn` is set on the server", in the completion note.

**Acceptance.**
- [ ] `grep -c '^Sentry__Dsn=' /opt/virtualeconomyindex/production.env` prints 1.
- [ ] The data processing agreement shows as accepted.
- [ ] After the first deploy with monitoring: a test exception from staging appears in the project.

**Out of scope.** Wiring the Sentry package into the hosts (workstream OPS or FND).

### OWN-008 Grafana Cloud account

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:grafana-account
- Depends on: OWN-002
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` decision HOST-7; `docs/06-architecture.md` sections 9.5 and 9.7

**Goal.** The hosts can export OpenTelemetry traces, metrics and logs to Grafana Cloud on its free tier. Time: 20 minutes. Cost: 0 (verify the current free-tier limits).

**Steps.**
1. Create an account at grafana.com with `hello@virtualeconomyindex.com` and create a stack named `virtualeconomyindex` in a European Union region.
2. Open the stack's OpenTelemetry (OTLP) connection page. Verify the current screen wording. It shows an OTLP endpoint URL, an instance identifier and lets you generate an access token.
3. Generate the token with write permission for metrics, logs and traces.
4. The page shows ready-made environment values. Store them under our names in both server environment files:

| Name | Value |
|---|---|
| `OpenTelemetry__Endpoint` | the OTLP endpoint URL |
| `OpenTelemetry__Headers` | the header value the page shows, in the form `Authorization=Basic <encoded instance identifier and token>` |

5. Accept the data processing agreement if it is offered separately (verify where it is found).
6. Send back to the agents: "`OpenTelemetry__Endpoint` and `OpenTelemetry__Headers` are set on the server", in the completion note.

**Acceptance.**
- [ ] Both names exist in `/opt/virtualeconomyindex/production.env`.
- [ ] After the first deploy with monitoring: the stack's Explore view shows metrics from the service `web`.

**Out of scope.** Dashboards and alert rules (workstream OPS, `docs/06-architecture.md` section 9.7).

### OWN-009 CSFloat account and API key

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:csfloat-api-key
- Depends on: OWN-004
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 2.4; `docs/06-architecture.md` sections 8 and 9.5

**Goal.** The CSFloat connector has a key, so price archiving can start in phase 0 (decision DATA-1). Time: 15 minutes. Cost: 0.

**Steps.**
1. Create or sign in to an account at csfloat.com. The site signs in through Steam (verify). Use a Steam account that holds no items you care about; the account never trades.
2. Open your profile, then the "developer" tab, and create an API key. Verify the current screen wording.
3. Write `Connectors__CsFloat__ApiKey=<key>` into `/opt/virtualeconomyindex/production.env`. Do not add it to staging: staging runs with every connector disabled.
4. For local fixture recording an agent may need one real response. Record it yourself: run the request the connector task gives you with your key, remove the key from the saved file, and hand over the file. Never give the key to an agent.
5. Send back to the agents: "`Connectors__CsFloat__ApiKey` is set on the server", in the completion note. Note that `docs/08` section 2.4 calls this secret `CSFLOAT_API_KEY`; the name in `docs/06-architecture.md` section 9.5 is the one to use.

**Acceptance.**
- [ ] `curl -s -o /dev/null -w "%{http_code}" -H "Authorization: <key>" "https://csfloat.com/api/v1/listings?limit=1"` prints `200` (the path is a "Verify" item in `docs/08`; record the working path).
- [ ] The name exists in the production environment file.

**Out of scope.** The connector (workstream ING, `connector:CsFloat`). The permission email to CSFloat (OWN-012).

### OWN-010 DMarket account and API key pair

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:dmarket-api-key
- Depends on: OWN-004
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 2.5; `docs/06-architecture.md` sections 8 and 9.5

**Goal.** The DMarket connector has a public and a secret key for signed requests. Time: 20 minutes. Cost: 0.

**Steps.**
1. Create an account at dmarket.com with `hello@virtualeconomyindex.com`. Deposit nothing and link no inventory; the account holds no balance and no items.
2. Open the account settings and find the trading API section. Generate a key pair. Verify the current screen wording. If DMarket offers scoped keys, choose a key with no trading and no withdrawal permission (verify whether scopes exist).
3. Write into `/opt/virtualeconomyindex/production.env`:

| Name | Value |
|---|---|
| `Connectors__DMarket__ApiKey` | the public key (lowercase hexadecimal) |
| `Connectors__DMarket__ApiSecret` | the secret key |

4. Confirm that the server clock is synchronised (`timedatectl` shows "System clock synchronized: yes"); signed requests fail when the clock is off by more than 2 minutes.
5. Send back to the agents: "the DMarket key pair is set on the server", in the completion note. Note that `docs/08` section 2.5 calls these `DMARKET_PUBLIC_KEY` and `DMARKET_SECRET_KEY`; the names in `docs/06-architecture.md` section 9.5 are the ones to use.

**Acceptance.**
- [ ] Both names exist in the production environment file.
- [ ] The key pair is shown as active in the DMarket settings.
- [ ] After the connector is deployed: `connector_health` shows a successful DMarket poll.

**Out of scope.** The connector (workstream ING, `connector:DMarket`). Joining the DMarket affiliate programme (OWN-020).

## During phase 0

### OWN-011 Telegram bots and bot tokens

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:telegram-bot-token
- Depends on: OWN-004
- Locks: none
- Owned paths: none
- Read first: `docs/06-architecture.md` sections 7, 9.5 and 9.7; `docs/04-traffic-growth-and-retention-playbook.md` section 5.3

**Goal.** Two Telegram bots exist: a private one that sends monitoring alerts to the owner from phase 0, and the public one that later serves price alerts and posts to the broadcast channel in phase 2. Time: 20 minutes. Cost: 0.

**Steps.**
1. In Telegram open a chat with the official account `@BotFather` (check the verification mark).
2. Send `/newbot`. Name: `Virtual Economy Index Operations`. Username: `VirtualEconomyIndexOperationsBot` (must end in `bot`; if taken, append a digit). Copy the token.
3. Send `/newbot` again. Name: `Virtual Economy Index`. Username: `VirtualEconomyIndexBot` (if taken, record the one you got).
4. Create a public channel named `Virtual Economy Index` with the link `t.me/virtualeconomyindex` (if taken, record the one you got). Add the public bot as an administrator with permission to post.
5. Open a chat with the operations bot and send any message, then read your own chat identifier: open `https://api.telegram.org/bot<operations token>/getUpdates` in a private browser window and note `message.chat.id`.
6. Store the values. The exact key names after `Notifications__Channels__Telegram__` are defined by the notifications task; the names below are the expected ones (verify against that task's configuration fragment before writing them).

| Name (server environment files) | Value |
|---|---|
| `Notifications__Channels__Telegram__BotToken` | token of the public bot |
| `Notifications__Channels__Telegram__BroadcastChannelIdentifier` | `@virtualeconomyindex` or the name you got |
| operations alert token and chat identifier | entered in Uptime Kuma's notification settings, not in an environment file, unless the operations task names a variable |

7. Send back to the agents: bot usernames and the channel link (not secret) in the completion note; "tokens are stored".

**Acceptance.**
- [ ] `https://api.telegram.org/bot<token>/getMe` returns `"ok":true` for both tokens.
- [ ] A test message sent with the operations token to your chat identifier arrives.
- [ ] The public bot is an administrator of the channel.

**Out of scope.** Bot commands and the post generator (workstreams ACC and GRO). Language channels (OWN-032, OWN-034).

### OWN-012 Marketplace permission emails

- Phase: 0
- Size: M
- Model: owner
- Provides: owner:marketplace-permission-emails
- Depends on: OWN-002
- Locks: none
- Owned paths: none
- Read first: `docs/01-decisions.md` decision DATA-6; `docs/08-data-sources-and-compliance.md` sections 2.3 to 2.9, 6.2, 7 and 12; `docs/05-monetisation-plan.md` sections 5.4 and 5.5

**Goal.** Every launch marketplace has been asked in writing for permission to display its prices and for its affiliate terms, and every reply is filed. This is the main protection against a database-right or terms complaint, and it starts the partnership pipeline. Time: 2 hours to send, then 15 minutes a week for replies. Cost: 0.

**Steps.**
1. Use template 7.1 of `docs/08-data-sources-and-compliance.md` (do not rewrite it here). Send from `partnerships@virtualeconomyindex.com`. For recipients that are partnership targets rather than data sources (GamerPay, SkinBaron, Tradeit.gg), use the shorter outreach template of `docs/05-monetisation-plan.md` section 5.4, or add its "Featured marketplace, free for three months" paragraph to template 7.1.
2. Fill the square brackets per recipient: the endpoint and interval come from the marketplace's subsection of `docs/08` section 2 (for example Skinport: `https://api.skinport.com/v1/items`, at most once every 5 minutes). Sign with your name and postal address, or the registration number once OWN-017 is done.
3. Find each recipient address on the marketplace's own contact, partner or business page on the day (the research recorded none: verify). Prefer a named partnerships address over a support form. Send GamerPay (Copenhagen) a request for a meeting.
4. Send in this order and fill the tracking table. Copy the table into `docs/tasks/done/OWN-012.md` and keep it current there.

| # | Recipient | Why | Data connector at launch | Template | Sent on | Reply on | Display permitted | History and indexes permitted | Preferred feed or rate | Affiliate terms | Logo permitted |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Skinport | European Union operator; written permission matters most | Yes | 7.1 | | | | | | | |
| 2 | CSFloat | Ask for a bulk price endpoint to replace the per-item crawl | Yes | 7.1 | | | | | | | |
| 3 | DMarket | Trading API used for display | Yes | 7.1 | | | | | | | |
| 4 | Waxpeer | Endpoint details unverified | Yes | 7.1 | | | | | | | |
| 5 | BitSkins | Documentation unavailable; ask for a feed | Yes, only if documented | 7.1 | | | | | | | |
| 6 | Market.CSGO | Display only; no agreement and no money until question 6 of OWN-018 is answered | Yes | 7.1, without point 4 | | | | | | | |
| 7 | White.market | Partner price file exists; still ask | Yes | 7.1 | | | | | | | |
| 8 | GamerPay | First founding partner target; Copenhagen | No | `docs/05` section 5.4 | | | | | | | |
| 9 | SkinBaron | German operator | No | `docs/05` section 5.4 | | | | | | | |
| 10 | Tradeit.gg | Public affiliate programme | No | join in OWN-020; email only if needed | | | | | | | |

5. Do **not** write to Valve. The Steam Community Market crawl is the grey area of decision DATA-4 and has its own kill switch.
6. Save every sent message and reply as a PDF in a private folder outside the repository named `contracts/marketplaces/<marketplace>/`. Keep them for five years.
7. A refusal: set `Connectors__<Name>__DisplayEnabled=false` (and `Connectors__<Name>__Enabled=false` if they ask us to stop collecting) in the production environment file within 24 hours, run `docker compose up -d worker web api`, and answer with template 7.3.
8. No reply after 14 days: send one reminder. No reply after 30 days: record "no reply"; display continues within the published limits.
9. Send back to the agents: for each "yes" with conditions, the preferred endpoint, rate, attribution wording and logo permission, written in the completion note so the connector configuration (`Connectors:<Name>:AttributionText`, `TermsUrl`, `TermsReviewedOnDate`) can be updated.

**Acceptance.**
- [ ] Rows 1 to 9 of the tracking table have a "Sent on" date.
- [ ] Each sent message is filed as a PDF.
- [ ] `docs/tasks/done/OWN-012.md` contains the tracking table.

**Out of scope.** Wiki and publisher messages for other games (OWN-032, OWN-034). Paid featured-marketplace offers (OWN-031).

### OWN-013 Reserve social and community account names

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:social-accounts
- Depends on: OWN-002
- Locks: none
- Owned paths: none
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` sections 5.1, 6.1, 6.2 and 14 (month 1)

**Goal.** The brand name is held on every channel the growth plan uses, before someone else takes it, and the API credentials for automated posting exist where they are free. Time: 90 minutes. Cost: 0 (verify that posting through the X API is still free at the volume of section 5.1; if it is paid, reserve the name only and record the price).

**Steps.**
1. Register with `hello@virtualeconomyindex.com`, display name "Virtual Economy Index", the same short description everywhere ("Neutral prices and indexes for virtual items. Not affiliated with Valve."), and a link to the site. Preferred handle `virtualeconomyindex`; where the length limit forbids it (X allows 15 characters: verify) use `veindex` and record what you got.

| Channel | Handle to try | Needed for | Credential to create now |
|---|---|---|---|
| X | `veindex` | Automated posts, phase 2 | Developer application and posting keys only if free |
| Bluesky | `virtualeconomyindex.com` (domain handle through a DNS `TXT` record `_atproto`) | Automated posts | App password, later |
| Telegram | done in OWN-011 | | |
| Discord | done in OWN-026 | | |
| YouTube | `@virtualeconomyindex` | Video, phase 4 | none |
| Steam | group named "Virtual Economy Index" | Name reservation only | none |
| Reddit | a **named founder account**, never a brand account | Comments from month 1 (OWN-016) | none |
| GitHub organisation | `virtualeconomyindex` | Public extension source, open dataset | none |

2. Do not post anything yet, except on the founder Reddit account (OWN-016).
3. Store posting credentials only when a growth task asks for them, under `Notifications__Channels__<ChannelName>__...` in the server environment files, with the key names that task's configuration fragment defines.
4. Send back to the agents: the table of handles and profile URLs in the completion note (they are printed in the footer, the press kit and `Organization` structured data `sameAs`).

**Acceptance.**
- [ ] Each profile URL in the completion note opens and shows the brand name.
- [ ] The Bluesky handle resolves as the domain (if the DNS record was added).

**Out of scope.** The post generator (workstream GRO). Extension stores (OWN-028).

### OWN-014 Google Search Console and BigQuery bulk export

- Phase: 0
- Size: M
- Model: owner
- Provides: owner:search-console
- Depends on: OWN-005
- Locks: none
- Owned paths: none
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 10.1 and 11.1; `docs/06-architecture.md` section 4.2 (`SearchConsoleInspectionJob`) and section 9.5

**Goal.** The domain is verified in Search Console, search data is exported to BigQuery from the first day (the export is never backfilled), and a service account lets the worker read indexation status. Time: 60 minutes. Cost: 0 at this size (BigQuery storage and queries stay inside the free allowance at launch: verify; a payment card may be required for the Google Cloud project).

**Steps.**
1. Create or choose the Google account that will own everything Google-related (Search Console, Google Cloud, later AdSense and Analytics). Use one account for all.
2. Open search.google.com/search-console, add a property, choose **Domain**, and enter `virtualeconomyindex.com`.
3. Google shows a `TXT` value that starts with `google-site-verification=`. In Cloudflare DNS add: type `TXT`, name `@`, content that value, DNS only. Return and press verify.
4. Open console.cloud.google.com and create a project named `virtualeconomyindex`. Note its project identifier.
5. In the project enable the BigQuery API and the Google Search Console API. Verify the current screen wording.
6. In Search Console, Settings, Bulk data export: enter the project identifier, keep the default dataset name `searchconsole`, choose a European Union dataset location, and follow the on-screen instruction to grant the Search Console service account the two roles it names in the project. Start the export. Expected tables: `searchdata_site_impression` and `searchdata_url_impression` (verify the names when the first data arrives, up to 48 hours later).
7. In Google Cloud, IAM, Service accounts: create a service account named `search-console-reader`, create a JSON key for it and download the file.
8. In Search Console, Settings, Users and permissions: add the service account's email address as a user with **Full** permission (the URL Inspection API needs more than restricted access: verify the minimum that works).
9. Store the whole JSON key, on one line, as `SearchConsole__ServiceAccountJson=<json>` in `/opt/virtualeconomyindex/production.env`. Delete the downloaded file.
10. Later, on the day `milestone:production-live` is reached: Search Console, Sitemaps, submit `https://virtualeconomyindex.com/sitemap.xml` (the sitemap index path is confirmed by the task that provides `seo:sitemaps`).
11. Send back to the agents: the Google Cloud project identifier and dataset name (not secret) in the completion note; "`SearchConsole__ServiceAccountJson` is set on the server".

**Acceptance.**
- [ ] Search Console shows the domain property as verified.
- [ ] Settings, Bulk data export shows the export as active.
- [ ] The service account is listed under Users and permissions.
- [ ] The name `SearchConsole__ServiceAccountJson` exists in the production environment file.

**Out of scope.** Google Analytics (only after OWN-029). The weekly check (OWN-021).

### OWN-015 Bing Webmaster Tools

- Phase: 0
- Size: S
- Model: owner
- Provides: owner:bing-webmaster
- Depends on: OWN-014
- Locks: none
- Owned paths: none
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 4.8 and 10.1; `docs/06-architecture.md` section 9.5

**Goal.** The site is verified at Bing, and the IndexNow key exists. Time: 20 minutes. Cost: 0.

**Steps.**
1. Open bing.com/webmasters and sign in (a Microsoft account, or the Google account of OWN-014).
2. Choose "Import from Google Search Console" and import `virtualeconomyindex.com`. Verify the current screen wording.
3. Generate the IndexNow key yourself: 32 hexadecimal characters, for example with `openssl rand -hex 16`.
4. Store it as `IndexNow__Key=<key>` in both server environment files. The key is not highly sensitive (the site serves it publicly at `/<key>.txt`), but it is kept with the secrets so it stays out of the repository.
5. After `milestone:production-live`: confirm in Bing Webmaster Tools, IndexNow section, that submissions are received, and submit the sitemap index if the import did not carry it.
6. Send back to the agents: "`IndexNow__Key` is set on the server", in the completion note.

**Acceptance.**
- [ ] Bing Webmaster Tools lists the site as verified.
- [ ] The name `IndexNow__Key` exists in the production environment file.
- [ ] After launch: `https://virtualeconomyindex.com/<key>.txt` returns the key.

**Out of scope.** The IndexNow job and key file route (workstream SEO). Yandex Webmaster (OWN-034).

### OWN-016 Recurring: community participation

- Phase: 0
- Size: S
- Model: owner
- Provides: none
- Depends on: OWN-013
- Locks: none
- Owned paths: none
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` sections 6.1, 6.2, 6.3, 5.2 and 14

**Goal.** The founder is a known, useful member of the trading communities before the site asks them for anything. Three months of real comments come before the first post. Time: 3 to 4 hours a week from month 1 (total growth hours per week follow the calendar in section 14: 4 in month 1 rising to 8 from month 4). Cost: 0.

**Steps.**
1. Before the first comment in a subreddit, read its rules page and note the date (the sizes and rules in section 6.1 are "Verify" items).
2. Monday to Thursday, 20 minutes a day: write real, helpful comments on r/csgomarketforum and r/cs2 from the founder account. No links to the site for the first 3 months. No second accounts, no automation, no vote requests.
3. From month 4, Friday: prepare the weekly recap self-post for r/csgomarketforum, after asking its moderators for consent once. Charts are images with the domain watermarked; source and method go in the first comment; no link in the title.
4. Event days (game update, new case): post one chart within 60 minutes, following section 3.5 of the playbook.
5. Phase 2, once: write the two Steam guides of section 6.2 (4 hours), with at most two contextual links each and no tagged links.
6. From phase 2: 30 minutes a week answering support in the own Discord server and bot listings.
7. Stop rule: a moderator warning ends posting in that subreddit for 3 months. Write every stop and every front-page result in `docs/growth-log.md` (ask an agent to commit the line).

**Acceptance.**
- [ ] First run: the founder account has at least 10 comments in one week and no removed comment.
- [ ] The rules-read date for each subreddit used is noted in the completion note.

**Out of scope.** Automated posts on other channels (workstream GRO). Paid acquisition tests (`docs/04` section 13).

## Before launch (phase 1)

### OWN-017 Business registration and accountant questions

- Phase: 1
- Size: M
- Model: owner
- Provides: owner:business-registration
- Depends on: none
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` sections 9 and 10.2 (steps 1, 2 and 8); `docs/08-data-sources-and-compliance.md` sections 9.6, 11.2 (question 8) and 12

**Goal.** The business has a registration number in the Danish Central Business Register (CVR), so the legal pages can name the controller, and the tax set-up is confirmed by an accountant before any money arrives. Needed before launch for the legal and contact pages, and before the applications in OWN-022 and OWN-029. Time: 2 to 3 hours plus one accountant meeting. Cost: registration of a sole proprietorship is believed to be free (verify at virk.dk); a private limited company needs share capital (believed 20,000 Danish kroner: verify) and a registration fee (verify); accountant 0 to 100 euro per month (estimate from the monetisation plan), or one paid hour.

**Steps.**
1. Decide the company form. The plan's recommendation: start as a sole proprietorship (enkeltmandsvirksomhed), and form a private limited company (anpartsselskab) before signing the first paid featured-marketplace or data licence contract. Ask the accountant (step 4) before registering if unsure.
2. Register at virk.dk with MitID. Verify the current screen wording. You will be asked for an industry code: describe the business as operating a website with price data and advertising (the accountant confirms the code).
3. Open a business bank account, or confirm with the accountant that a separate account at your existing bank is sufficient for a sole proprietorship.
4. Book one meeting with a Danish accountant and bring these questions. They are questions, not answers; write the replies down.

| # | Question for the accountant |
|---|---|
| 1 | Sole proprietorship or private limited company for this plan, given expected revenue in the model of `docs/05-monetisation-plan.md` section 2 and the liability of publishing price data? |
| 2 | When must I register for value added tax? Is the threshold still 50,000 Danish kroner of annual turnover, and should I register voluntarily at once? |
| 3 | Advertising income from Google Ireland and income from foreign affiliate programmes are understood to be business-to-business services under reverse charge. How and where do I report them? |
| 4 | Subscriptions are sold by a merchant of record (Polar, or Paddle), which is the seller to the consumer and pays me. How is my supply to the merchant of record treated for value added tax, and what must its invoices or statements contain? |
| 5 | Do I need the One Stop Shop scheme at all, given the merchant of record? |
| 6 | Which bookkeeping system satisfies the Danish digital bookkeeping requirement for my company form, and what must I keep for five years (contracts, click log, consent log)? |
| 7 | How are payouts in United States dollars and euro booked? |
| 8 | Which costs are deductible from day one (server, domain, keyword tool, lawyer)? |
| 9 | Which industry code and which wording of the business purpose avoid any reading as gambling or as trading in items? |

5. Record the registration number, legal name and address. Send back to the agents: these three values (public information) in the completion note, for `/legal/`, `/contact/`, the footer and the signature of the permission emails.
6. Record the accountant's answers in the completion note under "Verified facts"; an agent then corrects `docs/05-monetisation-plan.md` section 9 and `docs/08` section 9.6.

**Acceptance.**
- [ ] The business appears in a search on the public Central Business Register.
- [ ] The completion note contains legal name, address, registration number, company form and the answers to questions 2, 3 and 4.
- [ ] A bank account for the business exists.

**Out of scope.** Lawyer questions (OWN-018). Applying to the payment provider (OWN-022).

### OWN-018 Legal review and questions for a lawyer and the gambling authority

- Phase: 1
- Size: M
- Model: owner
- Provides: owner:legal-review
- Depends on: OWN-017
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` sections 9, 10, 11.2 and 12; `docs/05-monetisation-plan.md` section 9 and section 10.2 (step 7)

**Goal.** The privacy policy and terms are approved by the owner and reviewed by a lawyer, and the launch-blocking legal questions are answered in writing. `docs/08` section 12 requires questions 1, 2, 5 and 8 of section 11.2 before launch; question 8 is covered by OWN-017. Time: 4 hours of your time over two weeks. Cost: the lawyer's fee; no figure is in the specification. Ask two Danish firms that work with information technology law for a fixed price for the scope below (rough expectation 1,000 to 3,000 euro: an estimate to verify). The letter to the gambling authority is free.

**Steps.**
1. Wait until the content tasks have produced drafts of `/legal/privacy/`, `/legal/terms/`, `/legal/cookies/`, `/legal/affiliate-disclosure/`, `/legal/accessibility/` and `/methodology/data-sources/`. Read each yourself first and mark what is wrong.
2. Write to Spillemyndigheden (the Danish Gambling Authority) through the contact route on its website. Verify the current route. Ask question 1 word for word from the table. Keep the reply.
3. Send the lawyer the drafts and the questions. Ask for written answers.

| # | To whom | Question (from `docs/08` section 11.2) | Needed before |
|---|---|---|---|
| 1 | Spillemyndigheden, in writing | Do factual pages on the contents, odds and expected value of Valve's in-game containers, with no links to third-party case-opening sites, raise any concern under the Gambling Act? What is the exact advertising provision and its reach? | Launch |
| 2 | Lawyer | Is low-rate, anonymous collection from Steam Community Market public endpoints, shown with attribution, defensible given the Steam Subscriber Agreement, and what is the realistic worst case? | Launch (before the Steam connector is enabled) |
| 3 | Lawyer | Does hot-linking item images change the copyright position compared with hosting copies, and may our generated share images include item art? | Share images (phase 2) |
| 4 | Lawyer | Do the Danish catalogue rule and the database right reach our use of each European Union marketplace's documented API absent written permission, and is the permission wording in template 7.1 sufficient as a licence? | Launch if the fixed price allows, otherwise phase 2 |
| 5 | Lawyer | Review of the privacy policy and terms of use, including the minimum age, the Danish age of digital consent and the liability clause. | Launch |
| 6 | Lawyer | May we display prices from, and later accept affiliate payments from, a marketplace oriented to the Russian market, under current European Union sanctions? | Any agreement with Market.CSGO |
| 7 | Lawyer | Confirmation that skins commentary and named indexes need no financial licence, and whether the word "index" carries any benchmark-regulation risk. | Phase 2 press work |
| 8 | Accountant (OWN-017) | Timing of value added tax registration, treatment of the merchant-of-record contract, and reverse-charge reporting. | Launch |
| 9 | Lawyer | The Digital Services Act and European Accessibility Act exemptions at our size, and the Danish subscription-cancellation rules as they apply through a merchant of record. | Subscriptions (phase 3) |
| 10 | Lawyer | Whether selling aggregated indexes that include data from a source which only permitted "display" needs wider wording in that permission. | Paid tier (phase 3) |
| 11 | Lawyer | The exact subsections of the Danish Marketing Practices Act for labelling affiliate links, and of the Gambling Act for advertising unlicensed gambling (`docs/05` sections 1.3 and 9 mark both "Verify"). | Launch |

4. Re-read the Steam Subscriber Agreement and the Steam Web API Terms of Use yourself and note the date (decision DATA-4; `docs/08` section 12).
5. Write down, in one page each, the record of processing activities and the breach procedure (`docs/08` section 12), from the tables in `docs/08` section 8. An agent can draft both; you approve them.
6. Approve the final legal pages by commenting "approved by owner" on their pull request.
7. Send back to the agents: each answer, summarised without privileged detail, in the completion note under "Verified facts", plus every wording change the lawyer requires in the legal pages.

**Acceptance.**
- [ ] Written answers to questions 1, 2 and 5 are filed, with their dates in the completion note.
- [ ] The privacy and terms pull request carries the owner's approval and the lawyer's changes.
- [ ] The Steam terms re-read date is recorded.
- [ ] Questions 3, 4, 6, 7, 9, 10 and 11 each have an answer or a scheduled date.

**Out of scope.** Writing the legal pages (workstream CNT). Tax (OWN-017).

### OWN-019 Keyword research purchase

- Phase: 0
- Size: M
- Model: owner
- Provides: owner:keyword-research
- Depends on: VAL-001
- Locks: none
- Owned paths: none
- Read first: `docs/14-assumptions-evidence-and-validation.md` section 5 (VAL-E01) and section 6 (gate A); `docs/validation/VAL-E01/export-checklist.md`; `docs/03-search-engine-optimisation-playbook.md` section 10.4

**Goal.** One month of a keyword tool is bought and the eight exports of experiment VAL-E01 are made, so gate A (decision EVD-4) is decided on measured search volume before phase 1 is built, and cohort 2 and later are ordered by it. Do this in phase 0, as soon as VAL-001 has written the term lists. Time: one working day. Cost: about 130 to 140 United States dollars once (verify the price); cancel before the second month.

**Steps.**
1. Buy one month of Ahrefs or Semrush, whichever offers the exports below on its lowest plan today (verify export row limits on the plan page before paying).
2. Take the term lists, the audit sample and the file names from `docs/validation/VAL-E01/` (written by VAL-001). The file names in `export-checklist.md` are binding.
3. Make the eight exports of VAL-E01 as CSV files. The validation document is the authority for their content; this table is a summary.

| # | Export |
|---|---|
| 1 | Organic keywords with volume, position and landing page for csgoskins.gg, stash.clash.gg, csgodatabase.com, pricempire.com, tradeupspy.com, steamanalyst.com, csfloat.com and cs.money |
| 2 | Volume and difficulty for the seeded terms (about 4,700: item names bare and with "price", containers, tool, marketplace, glossary and head terms), plus four more countries for the top 500 |
| 3 | Top-ten results with authority and domain age for 500 sampled terms |
| 4 | Result-page features for those 500 terms |
| 5 | Referring domains of the neutral sites |
| 6 | Channel mix of the neutral sites |
| 7 | Keywords of incumbents in other verticals |
| 8 | Five-year trends for ten head terms |

4. Do the audit: search the 200 item queries of `audit-sample.txt` and record for each whether an overview is shown and whether a non-marketplace site with authority 40 or less holds a position from 3 to 10. Use the file name the checklist gives.
5. Cancel the subscription the same day and confirm the cancellation email.
6. Check the tool's licence for how exported data may be stored. If it forbids committing exports to a repository (verify), hand the files to the agent outside the repository (upload to the server under `/opt/virtualeconomyindex/keyword-research/`).
7. Send back to the agents: the location of the files and the export date in the completion note. VAL-002 reads them for gate A; the search plumbing workstream later loads them into the keyword table.

**Acceptance.**
- [ ] All eight exports and the audit file exist under the names in `export-checklist.md`.
- [ ] The subscription shows as cancelled.
- [ ] The completion note states tool, price paid and file location.

**Out of scope.** The model re-run and the gate A read-out (VAL-002, VAL-003). Loading the export and re-ranking cohorts (workstream SEO).

### OWN-020 Join the public affiliate programmes

- Phase: 1
- Size: S
- Model: owner
- Provides: none
- Depends on: OWN-012, OWN-017
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` sections 5.1, 5.2 and 5.5 and section 10.2 (step 4); `docs/06-architecture.md` section 8 (`Marketplaces:<Name>:AffiliateUrlTemplate`)

**Goal.** The affiliate programmes that have an open sign-up are joined and their terms recorded, so outbound links can carry parameters from the first comparison table. Time: 90 minutes. Cost: 0.

**Steps.**
1. Join DMarket's and Tradeit.gg's public programmes. As each connector goes live, join the in-account programmes of BitSkins, Waxpeer, Skinbid, White.market and Skins.cash. Verify every row of the table in section 5.1 on the programme's own terms page before joining.
2. Never join a programme of a gambling, case-opening or skin-betting site (decision POS-5), and do not join G2A.
3. For each programme record: the terms URL, the date read, the rate, the cookie length, the payout method and threshold, any rule on how links must be labelled, and the link format.
4. Send back to the agents: per marketplace, the link format as a template with a placeholder for the item address (for example `https://example.com/item/{path}?ref=<code>`). The referral code is not a secret; it goes into configuration as `Marketplaces:<Name>:AffiliateUrlTemplate` with `AffiliateEnabled` true, in a pull request by the monetisation workstream.
5. File the terms as PDF files in `contracts/affiliates/`.

**Acceptance.**
- [ ] DMarket and Tradeit.gg show an active affiliate dashboard.
- [ ] The completion note lists, per programme, terms URL, date, rate and link template.

**Out of scope.** The `/go/` redirect and labels (workstream MON). Direct partner deals (OWN-012 replies, OWN-031).

### OWN-021 Recurring: weekly indexation check

- Phase: 1
- Size: S
- Model: owner
- Provides: none
- Depends on: OWN-014, milestone:phase-1-live
- Locks: none
- Owned paths: none
- Read first: `docs/03-search-engine-optimisation-playbook.md` sections 2.5, 2.6, 10.2 and 10.3; `docs/01-decisions.md` decision SEO-2

**Goal.** Every Monday the owner decides, from fixed measurements, whether the next release cohort opens. This is the gate that keeps a new domain from flooding the index. Time: 30 minutes a week; plus 2 hours on the first Monday of each month for the monthly review of section 10.3. Cost: 0.

**Steps.**
1. Every Monday open Search Console, Page indexing report, and filter to the newest cohort's sitemap. Read and write down each row of the table in section 2.5: indexed share, "Crawled - currently not indexed" share, "Discovered - currently not indexed" trend, cohort age, Core Web Vitals, and the Google Search Status Dashboard. The log-based rows (Googlebot errors, response time) and the 200-URL spot check come from the owner dashboard once the search plumbing provides it; until then ask an agent to run the queries.
2. Decide by the rule of section 2.5: every row passes → open the next cohort that day; indexed share between 40 and 70 percent → hold and re-check next Monday; below 40 percent at four weeks, or "Crawled - currently not indexed" above 30 percent → follow section 2.6 and set `IndexationGate__Paused=true` if it says so.
3. Opening a cohort is done by the mechanism the search plumbing task provides (an owner page under `/account/` or a worker command; follow that task's completion note). Never edit the database by hand.
4. Add one row to `docs/tasks/done/indexation-log.md` with the date, the measurements and the decision (ask an agent to commit it).
5. First Monday of each month: run the checklist of section 10.3.

**Acceptance.**
- [ ] First run: `docs/tasks/done/indexation-log.md` has a row for the first Monday after cohort 1 was released.
- [ ] Each later row states "opened", "held" or "stalled" with the indexed share.

**Out of scope.** Building the dashboard and the gate (workstream SEO). Pruning decisions beyond section 2.7.

## Phase 2

### OWN-022 Payment provider account (merchant of record)

- Phase: 2
- Size: M
- Model: owner
- Provides: owner:payment-provider-account
- Depends on: OWN-017
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` sections 7.1, 7.2 and 10.2 (steps 5 and 6); `docs/01-decisions.md` decisions MON-2 and MON-3; `docs/06-architecture.md` section 9.5

**Goal.** Polar (or the fallback Paddle) has accepted the business in writing, the open facts about it are verified, and the sandbox and live credentials exist. Start at the beginning of phase 2 because approval can be slow; no billing task may start before written acceptance. Time: 2 hours, then waiting days to weeks. Cost: 0 to open; about 12 percent of a monthly Plus payment and about 7 percent of a yearly one in fees (verify).

**Steps.**
1. Apply at polar.sh with the business of OWN-017. Describe the business accurately: "Subscription to price data, history and alerts for video game items. We sell no items, hold no customer funds, run no trading and take no gambling money." Verify the current screen wording.
2. Ask support in writing, and keep the reply: "Do you accept a business that publishes price data for video game items (Counter-Strike 2 skins), with no trading and no gambling?" The reply is the written acceptance.
3. Verify these facts on Polar's own pages or with support, and record each answer:

| Fact to verify | Why |
|---|---|
| Current fee: percentage, fixed part, surcharge for international cards and for subscriptions, payout fees | Revenue model |
| One product can carry a euro price and a United States dollar price (5.99 euro and 6.99 dollars; 49 euro and 59 dollars; 24 and 29; 228 and 279) | Decision MON-2; if not possible, switch to the fallback |
| Payout to a Danish sole proprietorship or company, payout currency and minimum | Getting paid |
| Subscription pause, customer portal, sandbox | Churn features |
| Dispute fee and the dispute-rate threshold for closing an account | Risk |
| The billing descriptor can contain "VIRTUALECONOMYINDEX" | Dispute prevention |
| How the 14-day right of withdrawal is worded at checkout | `docs/05` section 9 |
| The acceptable-use policy on gambling-adjacent businesses | `docs/05` section 1.3 |

4. If Polar refuses, cannot price in both currencies, or cannot pay out to the business: apply to Paddle with the same description and verify the same table.
5. Ask an agent to record the verified answers in `docs/01-decisions.md` under MON-3 in its own pull request.
6. Create sandbox credentials first, live credentials when the billing tasks ask. Store them in the server environment files under `Billing__<ProviderName>__...` (for Polar: `Billing__Polar__AccessToken` and `Billing__Polar__WebhookSecret` are the expected names; verify against the billing task's configuration fragment). Sandbox values go to `staging.env`, live values to `production.env`.
7. When the billing task gives you the webhook address `https://virtualeconomyindex.com/webhooks/billing/<providerName>`, register it in the provider dashboard and store the signing secret.
8. Send back to the agents: the provider chosen, the written acceptance date and the verified table, in the completion note; "credentials are stored".

**Acceptance.**
- [ ] A written acceptance from the provider is filed.
- [ ] Every row of the verification table has an answer in the completion note.
- [ ] Decision MON-3 in `docs/01-decisions.md` is updated by a merged pull request.
- [ ] Sandbox credentials exist in `staging.env`.

**Out of scope.** Products, checkout and webhook code (workstream MON, `milestone:billing`).

### OWN-023 Transactional email provider

- Phase: 2
- Size: M
- Model: owner
- Provides: owner:email-provider
- Depends on: OWN-005
- Locks: none
- Owned paths: none
- Read first: `docs/research/04-stack-and-hosting.md` section 7 (transactional email); `docs/05-monetisation-plan.md` section 2.3; `docs/06-architecture.md` sections 7 and 9.5; `docs/08-data-sources-and-compliance.md` section 8.5

**Goal.** Automated email (magic links, alerts, the weekly report) is sent from a subdomain with SPF, DKIM and DMARC, through a provider, so alert volume cannot harm the mailboxes at simply.com. Time: 45 minutes. Cost: 0 up to about 3,000 emails a month, then about 20 dollars a month (verify). The provider is Resend (decision PROD-9); Amazon Simple Email Service is the fallback if Resend refuses the account or its free tier no longer covers the volume (verify the limits before signing up).

**Steps.**
1. Create an account at Resend with `hello@virtualeconomyindex.com`. Choose a European Union sending region if offered (verify).
2. Add the sending domain `mail.virtualeconomyindex.com`. The provider shows DNS records (typically one `MX` and one SPF `TXT` on a bounce subdomain and one or more DKIM records). Create each in Cloudflare exactly as shown, all DNS only (not proxied). Verify the current screen wording; do not copy record values from this file.
3. Add a DMARC record for the subdomain: type `TXT`, name `_dmarc.mail`, content `v=DMARC1; p=quarantine; rua=mailto:dmarc@virtualeconomyindex.com`.
4. Press verify at the provider and wait until the domain shows as verified.
5. Create an API key limited to sending from this domain.
6. Store it in both server environment files as `Notifications__Channels__Email__ApiKey=<key>` (expected name; verify against the notifications task's configuration fragment). The sender address is `Virtual Economy Index <alerts@mail.virtualeconomyindex.com>`, with reply-to `hello@virtualeconomyindex.com`.
7. Accept the provider's data processing agreement (`docs/08` section 12).
8. Send back to the agents: provider name, sending domain and sender address (not secret) in the completion note; "the key is stored".

**Acceptance.**
- [ ] The provider shows `mail.virtualeconomyindex.com` as verified.
- [ ] A test message sent through the provider to a Gmail address shows SPF, DKIM and DMARC as passed under "Show original".
- [ ] The key name exists in both environment files.

**Out of scope.** The email sender and templates (workstream ACC). The newsletter double opt-in (workstream ACC).

### OWN-024 Steam Web API key

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:steam-web-api-key
- Depends on: OWN-005
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 2.10 (the paragraph "Steam Web API key"); `docs/06-architecture.md` sections 7 and 9.5

**Goal.** Sign-in through Steam and "value my inventory" have a Steam Web API key. The key is never used by the price crawler. Time: 10 minutes. Cost: 0, but the Steam account must not be a limited account (believed to require at least 5 United States dollars spent on Steam, and the mobile authenticator: verify).

**Steps.**
1. Sign in at `https://steamcommunity.com/dev/apikey` with the Steam account that will hold the key. The licence is personal to the key holder, so use your own account, not a shared one.
2. Enter the domain name `virtualeconomyindex.com`, accept the Steam Web API Terms of Use (read them: 100,000 calls per day; a privacy policy is required and must say what Steam data is stored; no implied endorsement), and register. Verify the current screen wording.
3. Store the key as `Authentication__Steam__ApplicationKey=<key>` in both server environment files.
4. Send back to the agents: "`Authentication__Steam__ApplicationKey` is set on the server" and the date the terms were read, in the completion note.

**Acceptance.**
- [ ] The key page shows a key registered for `virtualeconomyindex.com`.
- [ ] The name exists in both environment files.
- [ ] After the sign-in task is deployed to staging: signing in through Steam works.

**Out of scope.** The sign-in flow and inventory feature (workstream ACC).

### OWN-025 Google sign-in credentials

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:google-sign-in-credentials
- Depends on: OWN-014
- Locks: none
- Owned paths: none
- Read first: `docs/06-architecture.md` sections 7 and 9.5; `docs/01-decisions.md` decision TECH-11

**Goal.** An OAuth client exists so visitors can sign in with Google. Time: 30 minutes, plus waiting if Google reviews the consent screen. Cost: 0.

**Steps.**
1. In the Google Cloud project `virtualeconomyindex` (OWN-014) open the OAuth consent screen (or "Google Auth Platform") section. Verify the current screen wording.
2. Configure: user type External; application name "Virtual Economy Index"; support email `hello@virtualeconomyindex.com`; home page `https://virtualeconomyindex.com/`; privacy policy `https://virtualeconomyindex.com/legal/privacy/`; terms `https://virtualeconomyindex.com/legal/terms/`; authorised domain `virtualeconomyindex.com`; scopes `openid`, `email`, `profile` only.
3. Publish the application (move it from testing to production). These scopes are not sensitive, so no long review is expected (verify).
4. Create credentials, OAuth client ID, type "Web application", with these authorised redirect addresses (the path is the default of the ASP.NET Core Google handler; verify against the sign-in task's completion note):

| Environment | Redirect address |
|---|---|
| Production | `https://virtualeconomyindex.com/signin-google` |
| Staging | `https://staging.virtualeconomyindex.com/signin-google` |
| Local | `http://localhost:5080/signin-google` |

5. Store in both server environment files: `Authentication__Google__ClientId=<client id>` and `Authentication__Google__ClientSecret=<client secret>`.
6. Send back to the agents: "Google sign-in credentials are set on the server", in the completion note.

**Acceptance.**
- [ ] The consent screen status is "In production".
- [ ] Both names exist in both environment files.
- [ ] After the sign-in task is deployed to staging: signing in with Google works.

**Out of scope.** The sign-in flow (workstream ACC). Google Analytics (after OWN-029).

### OWN-026 Discord application and server

- Phase: 2
- Size: S
- Model: owner
- Provides: owner:discord-application
- Depends on: OWN-013
- Locks: none
- Owned paths: none
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` sections 5.2 and 6.3; `docs/06-architecture.md` section 9.5

**Goal.** The Discord application for the installable bot exists with its token, and the own Discord server exists. Time: 45 minutes. Cost: 0.

**Steps.**
1. Sign in at `https://discord.com/developers/applications` with an account registered to `hello@virtualeconomyindex.com` and create an application named "Virtual Economy Index". Verify the current screen wording.
2. Fill the description ("Prices and indexes for virtual items. Not affiliated with Valve."), the privacy policy and terms addresses of the site.
3. Open the Bot section and create the bot user. Leave **all privileged gateway intents off** (the bot uses slash commands only). Copy the bot token.
4. Note the application identifier and the public key from the general information page.
5. Build the install link with scopes `bot` and `applications.commands` and exactly these permissions: Send Messages, Embed Links, Attach Files, Use Application Commands. Nothing else.
6. Create the own server "Virtual Economy Index" with the channels of section 6.3 (an agent can list them for you), and create one webhook in the announcements channel for automated posts.
7. Store in both server environment files (expected names; verify against the notifications and distribution tasks' configuration fragments):

| Name | Value |
|---|---|
| `Notifications__Channels__Discord__BotToken` | the bot token |
| `Notifications__Channels__Discord__ApplicationIdentifier` | the application identifier |
| `Notifications__Channels__Discord__PublicKey` | the public key |
| `Notifications__Channels__Discord__AnnouncementWebhookUrl` | the webhook address |

8. Later: at 60 servers, apply for verification of the developer (Discord requires it near 75 to 100 servers: verify). List the bot on top.gg, discordbotlist.com and the Discord App Directory when the growth task says it is ready.
9. Send back to the agents: the install link and the server invitation link (not secret) in the completion note; "tokens are stored".

**Acceptance.**
- [ ] The application page shows the bot with all privileged intents off.
- [ ] Using the install link on the own server adds the bot with only the four permissions.
- [ ] A test message posted to the webhook address appears in the announcements channel.

**Out of scope.** Bot commands (workstream GRO or ACC). Listings (when the bot works).

### OWN-027 Recurring: weekly growth dashboard

- Phase: 2
- Size: S
- Model: owner
- Provides: none
- Depends on: milestone:accounts
- Locks: none
- Owned paths: none
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` sections 16, 14 and 15

**Goal.** Every Monday the owner reads ten indicators against their targets and writes down each stop or double-down decision, so effort follows results. Time: 20 minutes a week. Cost: 0.

**Steps.**
1. Every Monday after 06:00 open the private growth dashboard under `/account/` (built in phase 2 by the growth workstream).
2. Enter the two indicators the site cannot measure: extension weekly active users summed from the three store dashboards (from phase 3), and new index citations found by news alerts (set a Google Alert for "Virtual Economy Index", "VEI CS2 100" and "virtualeconomyindex" once).
3. Apply the review rule of section 16: an indicator below half its target path for 4 weeks triggers the "stop" check of its channel; above 150 percent for 4 weeks triggers the "double down" action. The stop and double-down actions per channel are in the channel's section of the playbook.
4. Write each decision as one dated line in `docs/growth-log.md` (ask an agent to commit it).
5. Month 12: review every channel against its indicator and write next year's plan (calendar, section 14).

**Acceptance.**
- [ ] First run: `docs/growth-log.md` exists with a dated first entry.
- [ ] Each later Monday has either a decision line or the line "no change".

**Out of scope.** Building the dashboard (workstream GRO). The indexation check (OWN-021).

## Phase 3

### OWN-028 Browser extension store accounts

- Phase: 3
- Size: S
- Model: owner
- Provides: owner:browser-extension-store-accounts
- Depends on: OWN-017, OWN-018
- Locks: none
- Owned paths: none
- Read first: `docs/04-traffic-growth-and-retention-playbook.md` section 8

**Goal.** Developer accounts exist at the three stores so release 1.0 of the extension can be submitted. Allow 2 weeks for store review. Time: 60 minutes for the accounts; 2 hours a week in the launch month, then 30 minutes. Cost: Chrome Web Store one-time registration fee, believed 5 United States dollars (verify); Firefox Add-ons and Microsoft Edge Add-ons believed free (verify).

**Steps.**
1. Chrome Web Store: register as a developer at the Chrome Web Store developer dashboard with the Google account of OWN-014, pay the fee, verify the contact email, and declare whether you are a trader under European Union rules (you are: use the business details of OWN-017). Verify the current screen wording.
2. Firefox Add-ons: create a developer account at addons.mozilla.org with `hello@virtualeconomyindex.com`.
3. Microsoft Edge Add-ons: register in Microsoft Partner Center for the Edge programme.
4. Do not create a listing by hand. When the extension task hands over the packaged file and the listing text (name "Virtual Economy Index: prices and index for Steam Market"; the short description of section 8; single purpose statement; privacy policy link; "Not affiliated with Valve"), upload it at each store and answer the data-use questionnaire truthfully: the extension reads no Steam cookies or session data and collects no personal data.
5. If a store offers API credentials for automated publishing, create them only when the extension task asks, and store them as GitHub Actions secrets under the names that task defines.
6. Send back to the agents: the three publisher names and, after submission, the three listing addresses, in the completion note.

**Acceptance.**
- [ ] Each of the three developer dashboards opens and shows an active publisher account.
- [ ] After submission: each store shows the extension as "in review" or "published".

**Out of scope.** Building and packaging the extension (workstream GRO, `extension/`).

### OWN-029 Google AdSense application

- Phase: 3
- Size: M
- Model: owner
- Provides: owner:adsense-application
- Depends on: OWN-017, OWN-018, milestone:phase-1-live
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` sections 1.3, 3.1, 3.4, 4.1 and 10.2 (steps 9 and 10); `docs/01-decisions.md` decisions MON-4, MON-6 and POS-5

**Goal.** The site is approved for Google AdSense with every gambling-like category blocked before the first advertisement is served. Apply only when the trigger is met: cohorts 1 and 2 at least 70 percent indexed and at least 15,000 monthly sessions. Time: 90 minutes, then days to weeks of review. Cost: 0; Google pays 68 percent of advertiser spend, monthly, above a threshold believed to be 70 euro (verify).

**Steps.**
1. Confirm the trigger from the indexation log (OWN-021) and Cloudflare Web Analytics.
2. Apply at adsense.google.com with the Google account of OWN-014, the site `virtualeconomyindex.com`, and the business details of OWN-017 as the payee. Verify the current screen wording.
3. Google gives a publisher identifier (`pub-...`) and asks for proof of ownership. Send the publisher identifier (not secret) to the monetisation agent; the task that owns `/ads.txt` switches it from `Placeholder` mode to the real line, and the advertising configuration receives the identifier. Use the ads.txt method for verification, not a pasted script tag, because no Google tag may load before consent (decision MON-6).
4. **In the same session**, before approval: open Brand safety (blocking controls) and block every category in the table of `docs/05-monetisation-plan.md` section 1.3: gambling and betting with all sub-categories; case opening and skin betting advertisers by address list; cryptocurrency casinos and leveraged trading; loot-box shops; get-rich-quick, binary options and contracts for difference; game cheats, account sellers and boosting; adult content, dating, tobacco, vaping, alcohol, weapons; G2A. Take a dated screenshot of the blocking page.
5. Turn **Auto ads off**. Slots are placed only by the site's own templates (decision MON-7).
6. Complete OWN-030 before any advertising is enabled in production.
7. After approval and after OWN-030 is live: tell the monetisation agent to enable advertising (`Advertising:Enabled`, `Advertising:Network` = AdSense) by pull request. Only then create the Google Analytics property (step 10 of section 10.2) and hand its measurement identifier to the agent.
8. Enter tax and payment details in AdSense when asked.
9. Send back to the agents: the publisher identifier and the approval date in the completion note.

**Acceptance.**
- [ ] AdSense shows the site as "Ready".
- [ ] `https://virtualeconomyindex.com/ads.txt` shows the Google line with your publisher identifier.
- [ ] The dated screenshot of blocked categories is filed.
- [ ] Auto ads are off.

**Out of scope.** Slot code and consent wiring (workstream MON). NitroPay, Playwire and Venatus (OWN-031).

### OWN-030 Consent management platform

- Phase: 3
- Size: S
- Model: owner
- Provides: owner:consent-platform
- Depends on: OWN-029
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` sections 4.1 to 4.5; `docs/01-decisions.md` decision MON-6; `docs/08-data-sources-and-compliance.md` section 8.6

**Goal.** A consent message certified by Google, with Consent Mode version 2, is published before any advertising or Google Analytics tag loads. Choice: Google Privacy and messaging inside the AdSense account; fallback CookieYes. Time: 45 minutes. Cost: 0 for Google's tool (verify); CookieYes free or lowest paid tier (verify certification, page-view cap and price).

**Steps.**
1. In AdSense open Privacy and messaging and create a European regulations message for `virtualeconomyindex.com`. Verify the current screen wording.
2. Verify the four points of section 4.1 and record each answer:

| Point to verify | If it fails |
|---|---|
| (a) The tool is still free and certified by Google | Use CookieYes |
| (b) Which Transparency and Consent Framework version Google requires | Record it for the agent |
| (c) The first layer can show a "Do not consent" button of equal prominence to "Consent" (Danish rules require it) | Use CookieYes |
| (d) It exposes the standard `__tcfapi` interface so non-Google tags can read the choice | Use CookieYes |

3. Configure the message: both buttons on the first layer with equal size and colour weight; a "Manage options" link; languages English only; link to `https://virtualeconomyindex.com/legal/cookies/`; a privacy and cookie settings link that the site footer can call to reopen the message.
4. Set the regions as section 4.4 specifies (the agent's configuration follows the same table).
5. Publish the message. Tell the monetisation agent which provider is live: `Consent:Provider` becomes `GooglePrivacyAndMessaging` or `CookieYes` by pull request. For CookieYes, hand over the site key shown in its dashboard (not secret).
6. On staging first, then production: open the site in a private window from a European Union address and confirm with the browser's network panel that no request goes to a Google advertising or analytics host before you press "Consent", and none at all after "Do not consent".
7. Send back to the agents: the provider, the four verified answers and the publication date in the completion note.

**Acceptance.**
- [ ] The consent message shows both buttons with equal prominence on a phone and a desktop screen.
- [ ] The network check of step 6 passes on production.
- [ ] The completion note records answers (a) to (d).

**Out of scope.** The consent wrapper, the end-to-end test that asserts no third-party request before consent, and the cookie page (workstreams MON and CNT).

### OWN-031 Recurring: monthly compliance and money routine

- Phase: 3
- Size: S
- Model: owner
- Provides: none
- Depends on: OWN-029
- Locks: none
- Owned paths: none
- Read first: `docs/05-monetisation-plan.md` sections 1.3, 3.1, 5.4 and 10.2 (steps 11 to 14); `docs/08-data-sources-and-compliance.md` section 11.1 (risks 6 and 14); `docs/06-architecture.md` section 9.6

**Goal.** Once a month the owner re-checks the things that drift: blocked advertising categories, backups, free-tier limits and the triggers for the next money step. Time: 60 minutes on the first day of each month. Cost: 0.

**Steps.**
1. Re-check the blocked advertiser categories in every advertising console (section 1.3). Any gambling-like advertisement seen on the site: block the advertiser the same day and record it.
2. Read the result of the monthly restore test in `docs/tasks/done/` (the operations workstream runs it); if there is none for the month, ask for it.
3. Check usage against the free tiers of Cloudflare R2, Sentry, Grafana Cloud and the email provider, and the server's disk use.
4. Check the money triggers and act when one is met:

| Trigger | Action |
|---|---|
| First month with 100,000 page views | Apply to NitroPay; ask for the revenue share in writing; ask whether it bundles a consent platform |
| A marketplace received more than 500 outbound clicks in a month | Send it the paid featured-marketplace offer of section 5.4 with its click statistics |
| 100,000 monthly sessions | Featured-marketplace fees start (rate card of section 5.4); form the private limited company before the first paid contract (OWN-017 step 1) |
| 500,000 monthly page views | Ask Playwire for written terms and a minimum guarantee |
| 1,500,000 monthly page views | Ask Venatus for the same |
| 5,000 newsletter subscribers | Newsletter sponsorship may be offered (never to gambling sites) |

5. Review the removal log and unanswered partnership emails (OWN-012 table).
6. Once a year: re-read the Steam Subscriber Agreement and each connector's terms, and update `TermsReviewedOnDate`.
7. Write one line per month in `docs/growth-log.md` (ask an agent to commit it).

**Acceptance.**
- [ ] First run: a dated line "monthly routine done" exists in `docs/growth-log.md`, with the result of step 1.

**Out of scope.** The weekly routines (OWN-021, OWN-027).

### OWN-032 Expansion accounts and permission messages for phase 4

- Phase: 3
- Size: M
- Model: owner
- Provides: none
- Depends on: OWN-012
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 4 and template 7.2; `docs/04-traffic-growth-and-retention-playbook.md` sections 12 and 14 (month 6, "wiki outreach"); `docs/tasks/EXP-expansion.md` tasks EXP-002, EXP-008, EXP-013 and EXP-022 to EXP-025

**Goal.** The "ask first" messages and developer accounts that phase 4 needs are done in month 6, so the expansion tasks are not blocked when phase 4 starts. Time: 2 hours. Cost: 0; later about 100 euro per language for one native-speaker review of the translated templates (four languages in phase 4).

**Steps.**
1. RuneScape wiki (Old School RuneScape and RuneScape 3): if OWN-035 already sent this message for the pilot fallback, copy its result into the table and send nothing; otherwise send template 7.2 of `docs/08` to the maintainers of the real-time prices API. They ask users to reach them on their Discord server (verify the current contact route on the API's documentation page). One message covers both games. Do this before any advertising is shown beside this data. If the answer is no, the API is not used; record it.
2. Blizzard Game Data API (WoW Token): read the developer terms; create a client at the Battle.net developer portal with the redirect address left empty (client credentials flow). Verify the current screen wording. Store `Connectors__BlizzardGameData__ApiKey` (client identifier) and `Connectors__BlizzardGameData__ApiSecret` (client secret) in `/opt/virtualeconomyindex/production.env`.
3. Steam Community Market games (Rust, Dota 2, Team Fortress 2): no new message is needed; they are covered by the marketplace emails of OWN-012. Confirm that no marketplace reply limited its permission to Counter-Strike 2; if one did, write to it again.
4. Localisation: create a Telegram channel per phase 4 language through the public bot of OWN-011 when the language task asks (Brazilian Portuguese and Turkish in the playbook; German and Polish only if the growth log says so), and find one native-speaking reviewer per language (German, Polish, Brazilian Portuguese, Turkish), paid per job.
5. Fill the tracking table in the completion note.

| Source | Action | Sent or done on | Reply on | Result | Conditions (attribution, limits) |
|---|---|---|---|---|---|
| RuneScape wiki real-time prices | Template 7.2 | | | | |
| Blizzard Game Data API | Terms read; client created | | | | |
| Marketplace permissions cover other Steam games | Check replies | | | | |

6. Send back to the agents: each result and condition in the completion note; "Blizzard credentials are stored".

**Acceptance.**
- [ ] The message to the wiki maintainers has a sent date and is filed.
- [ ] Both Blizzard names exist in the production environment file.
- [ ] The tracking table is in `docs/tasks/done/OWN-032.md`.

**Out of scope.** Reading terms that need no account (the EXP verification tasks do that). Phase 5 sources (OWN-034).

## Later

### OWN-033 simply.com renewal decision

- Phase: 4
- Size: S
- Model: owner
- Provides: none
- Depends on: OWN-005
- Locks: none
- Owned paths: none
- Read first: `docs/research/04-stack-and-hosting.md` section 1 (the table and the "Money note"); `docs/05-monetisation-plan.md` section 2.3; `docs/01-decisions.md` decision HOST-3

**Goal.** Before the first-year price ends, the owner decides whether to keep the simply.com Standard Suite or downgrade to the domain-only product. The research read a first-year price of 4.95 Danish kroner a month and a renewal price of 129.95 Danish kroner a month (1,559.40 a year including Danish value added tax, about 17.40 euro a month), which is nearly the cost of the server. Time: 45 minutes, at least one month before the renewal date. Cost: the decision saves or costs about 17 euro a month.

**Steps.**
1. On day 1 already: open the simply.com control panel, find the renewal date and the renewal price of the plan, and put a reminder in your calendar 6 weeks before that date. Verify both figures; the research flagged the renewal price as "higher than expected, confirm in the control panel".
2. Verify that the "Only domains" product (believed 0 Danish kroner a month plus the yearly domain fee) exists and whether a downgrade keeps the domain, DNS control and the ability to set external name servers.
3. Verify whether mailboxes survive the downgrade. The research assumes they do not.
4. Decide with this table:

| Option | Monthly cost (verify) | Consequence |
|---|---|---|
| Keep Standard Suite | about 17.40 euro | Nothing changes |
| Downgrade to domain-only and move mailboxes to a mailbox provider | domain fee plus the mailbox provider's price (verify; typically a few euro per mailbox) | Recreate the six addresses of OWN-002 at the new provider; replace the `MX`, SPF and DKIM records in Cloudflare; move stored mail |
| Transfer the domain to another registrar and move mailboxes | registrar's yearly fee plus mailbox provider | As above, plus a domain transfer |

5. If mailboxes move: create the new mailboxes first, change the `MX`, SPF and DKIM records in Cloudflare, send test messages to and from all six addresses, and only then downgrade.
6. Send back to the agents: the decision and the new monthly cost in the completion note, so `docs/05-monetisation-plan.md` section 2.3 and decision HOST-3 can be corrected.

**Acceptance.**
- [ ] The renewal date and verified renewal price are in the completion note.
- [ ] After the decision: all six addresses receive and `partnerships@` sends with SPF and DKIM passing.

**Out of scope.** Any change to the server or to Cloudflare beyond mail records.

### OWN-034 Expansion accounts and permission messages for phase 5

- Phase: 4
- Size: M
- Model: owner
- Provides: none
- Depends on: OWN-032
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 4 and template 7.2; `docs/03-search-engine-optimisation-playbook.md` section 4.12; `docs/04-traffic-growth-and-retention-playbook.md` section 12; `docs/tasks/EXP-expansion.md` tasks EXP-026, EXP-028, EXP-030, EXP-032, EXP-034, EXP-036, EXP-038 and EXP-040

**Goal.** The "ask first" messages and accounts for the phase 5 economies and for Russian are done near the end of phase 4. Time: 3 hours. Cost: 0, plus about 100 euro for the Russian review, plus any legal advice on sanctions.

**Steps.**
1. Send the messages below. Adapt template 7.2 (planned use, request rate, attribution, advertising and paid tier statement, "if the answer is no, we will not use it").

| Source | Action (from `docs/08` section 4) | Sent or done on | Reply on | Result | Conditions |
|---|---|---|---|---|---|
| Universalis (Final Fantasy XIV) | Courtesy message to the maintainers about volume and advertising | | | | |
| Path of Exile official developer API | Apply for access (registration is by request) | | | | |
| poe.ninja | Ask the owner before using anything of theirs | | | | |
| warframe.market | Ask; terms unread | | | | |
| Cardmarket price guides | **Written permission before any use** | | | | |
| Pokémon TCG API | Check that it still exists and whether it moved to a paid successor; create the free key if it exists | | | | |
| EVE Online developer licence | Read; no message. Create a developer application only if the EXP task says one is needed | | | | |
| Guild Wars 2 | No message; the EXP task reads the terms | | | | |
| Scryfall | Asked in phase 1 for the pilot (OWN-035); write again only if EXP-036 finds that the full catalogue raises a point the first answer did not cover | | | | |
| backpack.tf (Team Fortress 2 key prices in metal) | Only if you want that feature; otherwise skip | | | | |

2. Store any key under `Connectors__<Name>__ApiKey` in the production environment file, with `<Name>` as the EXP connector task spells it (for example `Connectors__PokemonTcg__ApiKey`).
3. Russian: register the site at Yandex Webmaster and verify by DNS `TXT` record; create the Russian Telegram channel; ask the lawyer whether showing Russian-language pages and running a Russian channel raise any sanctions or payment issue before any monetisation (question 6 of OWN-018 extended).
4. Trading-card affiliate programmes (eBay Partner Network, TCGplayer): join only when the trading-card pages exist, and record the terms as in OWN-020.
5. Send back to the agents: the tracking table in the completion note; "keys are stored".

**Acceptance.**
- [ ] Every row of the table has a date or the word "skipped" with a reason.
- [ ] `docs/tasks/done/OWN-034.md` contains the table.
- [ ] For each "no" or "no reply" on an "ask first" source, the matching EXP build task is marked blocked in the completion note.

**Out of scope.** Building any connector (workstream EXP).

### OWN-035 Permission questions for the second-vertical pilot

- Phase: 1
- Size: S
- Model: owner
- Provides: owner:pilot-source-permission
- Depends on: OWN-002, EXP-041
- Locks: none
- Owned paths: none
- Read first: `docs/08-data-sources-and-compliance.md` section 4.1 and template 7.2; `docs/expansion/sources/scryfall.md`; `docs/expansion/sources/scryfall-permission-question.md`; `docs/02-product-specification.md` section 2.7 (paragraph "Single-exchange games"); `docs/01-decisions.md` decision POS-6

**Goal.** Scryfall has been asked in writing about every point its published rules leave open, the Old School RuneScape wiki maintainers have been asked the same day so the fallback is ready, and the three open points of the pilot are decided. This task has the highest number in this file but belongs at the start of phase 1: do it as soon as EXP-041 is merged. Time: 45 minutes, then waiting. Cost: 0.

**Steps.**
1. Read the record and the question file that EXP-041 wrote. If the question file says "No question needed", skip step 2.
2. Send the question to Scryfall from `hello@virtualeconomyindex.com`, through the contact route its website names (verify the current route). Do not change the commitments in the text: daily bulk file only, attribution and a link on every page, pages free, and "if the answer is no, we will not use it".
3. The same day, send template 7.2 of `docs/08` to the maintainers of the Old School RuneScape wiki real-time prices API, with the four questions of `docs/08` section 4.1 (fallback paragraph). They ask to be reached on their Discord server (verify the current contact route on the API's documentation page).
4. Decide the three points under "Points for the owner" in the record (single-source rule and dollar price only; what "current" means for a daily file; no card images) by accepting or changing each in the pull request of EXP-041, or in the completion note if that pull request is already merged.
5. File each reply. A "no" from Scryfall, or no reply when the pilot pages are due to be composed (the agent running EXP-046 asks), switches the pilot to Old School RuneScape; a "no" from both sends the choice of pilot back to you, because decision POS-6 names no third option.
6. Send back to the agents: the tracking table in the completion note.

| Source | Sent on | Reply on | Result | Conditions (attribution, limits, advertising, paid tier) |
|---|---|---|---|---|
| Scryfall | | | | |
| Old School RuneScape wiki real-time prices | | | | |

**Acceptance.**
- [ ] Both messages have a sent date, or the Scryfall row says "No question needed".
- [ ] The three points are decided in writing.
- [ ] `docs/tasks/done/OWN-035.md` contains the table and names the pilot game (`mtg` or `osrs`).

**Out of scope.** Reading the terms (EXP-041). Building anything (workstream EXP). The phase 4 and 5 messages (OWN-032, OWN-034).
