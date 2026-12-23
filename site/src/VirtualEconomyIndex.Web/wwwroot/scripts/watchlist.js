/* size-budget-bytes: 1024 */
// Sends the list this browser keeps to the page's own address and puts the answer, the same items with prices, on the page.
const { read } = window.virtualEconomyIndexWatchlist;
const list = document.querySelector("[data-watchlist-page]");
const failed = document.querySelector("[data-watchlist-failed]");
let latest = 0;

// A removed item stays until the next visit, so that it can be starred again; only an item that is not on the page needs the server.
const refresh = async () => {
  const entries = read();
  const shown = new Set([...list.querySelectorAll("button[data-watch]")].flatMap(({ dataset }) => [dataset.watch, dataset.watchAlias]));
  if (entries.every(({ path }) => shown.has(path))) return;
  const request = ++latest;
  list.setAttribute("aria-busy", "true");
  try {
    const response = await fetch(location.pathname, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ version: 1, entries }),
    });
    if (!response.ok) throw new Error(response.status);
    const answer = await response.text();
    if (request !== latest) return;
    list.innerHTML = answer;
    failed.hidden = true;
    list.dispatchEvent(new Event("stage-added", { bubbles: true }));
  } catch {
    if (request === latest) failed.hidden = false;
  }
  if (request === latest) list.removeAttribute("aria-busy");
};

refresh();
document.addEventListener("watchlist-changed", refresh);
["storage", "pageshow"].forEach((name) => addEventListener(name, refresh));
