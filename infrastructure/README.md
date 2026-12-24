# Running the site: a guide for the owner

The site runs on the simply.com suite. There is no server of our own, no staging and no separate monitoring (decisions MIN-1 to MIN-6). Technical detail for the publish files is in `infrastructure/publish/README.md`.

## What happens when something is merged

1. GitHub builds the site for Windows (`win-x86`, self-contained) and puts the secrets into `web.config`.
2. It uploads `app_offline.htm` so IIS lets go of the old files, uploads the changed files by FTP over TLS, then deletes `app_offline.htm`.
3. It opens `https://virtualeconomyindex.com/health`. If the site does not answer, the run fails and GitHub emails you.

A publish takes about 3 minutes. Every merge to `main` publishes to the real site, because there is no staging.

## Roll back

In GitHub, open the pull request that broke the site, press "Revert", and merge the revert. That publishes the old code again. Do not delete files on the suite by hand. Never delete `App_Data/` (the application keeps its keys there) or the subdomain folder of the other application.

## Publish by hand from Visual Studio

Only when GitHub Actions is down. The steps are in `infrastructure/publish/README.md`, section "Publishing by hand from Visual Studio".

## Where errors show

- `/owner/status/` on the site (type your owner key once) lists jobs, the last calls of the job runner and recent errors. It arrives with a later task; until then, errors are in the `application_log` table of the database.
- GitHub emails you when a publish fails. The run's log shows which step failed and never shows a secret.

## Change a secret

GitHub, repository, Settings, Secrets and variables, Actions: edit the secret. Then Actions, "Deploy", "Run workflow" on `main`. The new value reaches the site with that publish. Type secrets only into GitHub, never into a chat or a file. A secret whose name contains a double underscore (for example `CONNECTORS__CSFLOAT__APIKEY`) becomes a setting of the same name. `OWNER_KEY` uses letters and digits only.

## Run one job by hand

Open `https://virtualeconomyindex.com/jobs/run?key=<your owner key>&job=<JobName>` in a browser. It runs one step of that job and prints a summary. Without `job=` it does what the URL cron does every 5 minutes. Without the right key the address answers 404.

## Upgrades: switch on only when the signal appears (MIN-6)

Full steps are in `docs/06-architecture.md`, section 13.

| Upgrade | Switch it on when |
|---|---|
| Cloudflare in front | Abusive traffic the rate limits cannot absorb, slow pages even with the cache, or traffic towards 1 million page views a month |
| A small separate server for background work | Jobs have pending work at most calls for a week, or a job needs a process that stays alive |
| Larger database | The database passes the size limit in architecture section 10 |
| Table partitioning | Data retention needs more than 30 minutes a day, or the price tables pass about 20 GB |
| Staging | A second developer, or two bad publishes in a month |
| Error tracking (Sentry) | You find errors only by reading the log, more than once a week |
| Uptime monitoring | You hear about an outage from a visitor, the URL cron stops unnoticed, or paying subscribers exist |
| External backups | Paying subscribers exist, the price archive is older than 3 months, or simply.com has an incident |
