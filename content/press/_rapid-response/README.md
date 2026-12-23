# Rapid response kit

Working material for the day a game update moves prices. Nothing in this folder is ever published: names that start with an underscore are skipped by the site.

Start with `checklist.md`. It names every step and the text each one uses.

- `checklist.md`: what to do, in order.
- `press-note.md.template`: the note. To publish it, save it as `content/press/<yyyy-mm-dd>-<words>.md` with the front matter of `content/pages/about.md`, a slug equal to the file name and `status: published`. It is then served at `/press/<yyyy-mm-dd>-<words>/`. Link to it from a section "Press notes" in `content/press/index.md`, newest first.
- `chart-post.md.template`: the post with the chart.
- `journalist-email.md.template`: the personal email.
- `rehearsal.md`: one dry run before the first real event.

The page about the update itself is made from `content/updates/_templates/`, whose `README.md` has its own steps.
