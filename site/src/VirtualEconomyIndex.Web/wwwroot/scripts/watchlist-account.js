/* size-budget-bytes: 1024 */
// Keeps the list of this browser and that of the signed-in account the same. The key "watchlist-account" remembers what the last
// answer left here: {"account":"7","paths":["/cs2/items/…/"]}. An item that is on it and no longer on the list was removed here.
const { read } = window.virtualEconomyIndexWatchlist;
const { account, address, shown } = document.querySelector("[data-watchlist-account]").dataset;
const pathsOf = (entries) => entries.map(({ path }) => path);

const readKnown = () => {
  try {
    const known = JSON.parse(localStorage.getItem("watchlist-account"));
    return known.account === account ? known.paths : [];
  } catch {
    return [];
  }
};
const writeKnown = (paths) => localStorage.setItem("watchlist-account", JSON.stringify({ account, paths }));

let isFirst = true;
const save = async () => {
  const entries = read();
  const known = readKnown();
  const response = await fetch(address, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ version: 1, entries, known }),
  });
  if (!response.ok) return;
  const answer = await response.json();
  // A star pressed in the meantime has its own save waiting; it must know what this one sent.
  if (JSON.stringify(read()) !== JSON.stringify(entries)) return writeKnown([...new Set([...known, ...pathsOf(entries)])]);
  localStorage.setItem("watchlist", JSON.stringify(answer));
  writeKnown(pathsOf(answer.entries));
  // The stars and the list read the list again, as when another tab changed it.
  dispatchEvent(new Event("storage"));
  // The account home was printed before this browser brought its own stars: once more, with them.
  if (shown !== undefined && isFirst && pathsOf(answer.entries).sort().join(" ") !== shown) location.reload();
  isFirst = false;
};

let last = Promise.resolve();
const saveNext = () => {
  last = last.then(save).catch(() => {});
};
saveNext();
document.addEventListener("watchlist-changed", saveNext);
