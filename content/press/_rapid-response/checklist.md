# Checklist for the day of an update

"Owner" steps leave the site or speak for it, so they wait for the owner. Claude prepares everything else.

## Timeline

| Time after the update | Prepared by Claude | Owner |
|---|---|---|
| 0 to 5 minutes | Notice the update: the official Counter-Strike news on Steam, or an index that moves more than 4 percent in 6 hours | Nothing |
| 5 to 30 minutes | Draft the update page from `content/updates/_templates/` | Read the patch notes; agree on two sentences that explain them |
| 30 to 60 minutes | Chart and post text | Approve, then post |
| 60 to 120 minutes | Press note with every figure filled in | Approve the two quotable sentences |
| 120 to 180 minutes | One personal email per reporter, as drafts | Send them; stay reachable for questions |

There is no alert by message yet, and nothing is posted by itself: until the automatic part is built, each step above is started by hand.

## Steps

1. [ ] Confirm that the update is real: open the official post on the Steam news page of the game and copy its address. It is the first source of everything below.
2. [ ] Check the update page (`/cs2/updates/<slug>/`): figures, item names, pictures and the times of the prices.
3. [ ] Write the explanation in two sentences and publish the page. The sitemap picks it up.
4. [ ] Fill in `chart-post.md.template`. The chart is on `/indexes/cs2-100/`; its live version for other sites is under "Use this chart".
5. [ ] Owner: post the chart where it fits. Read the rules of that community first, in section 6.1 of `docs/04-traffic-growth-and-retention-playbook.md`.
6. [ ] Owner: post it in the `#game-updates` channel, if there is one, and pin it.
7. [ ] If the index moved more than 4 percent: publish the press note (`press-note.md.template`), then the owner sends the emails (`journalist-email.md.template`).
8. [ ] Note the event for the weekly email, once there is one.
9. [ ] After 24 hours: replace early figures on the update page with settled ones, and write visits, citations and links into `docs/growth-log.md`.

## Before anything goes out

- Every figure is on the site, with its time, and can be opened by the reader.
- A price is what sellers ask. Never write that something "sold for" it.
- The first hours are noisy. Below 4 percent there is no press note.
- No reason is given that the official post does not give. "After the update" is a fact, "because of the update" is a claim.
- No figure for the whole market until it has been compared with other published totals.
