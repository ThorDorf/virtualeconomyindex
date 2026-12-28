/* size-budget-bytes: 500 */
// A list links to "…/#range=7-days", so that search engines read the address of the page itself. The page opens over that period when the link is used.
const open = (event) => {
  const link = event.target.closest?.('a[href*="/#range="]');
  if (link) link.href = link.getAttribute("href").replace("/#range=", "/?range=");
};

for (const kind of ["pointerdown", "click", "auxclick"]) addEventListener(kind, open, true);
