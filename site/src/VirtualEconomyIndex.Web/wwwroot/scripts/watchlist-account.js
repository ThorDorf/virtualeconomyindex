/* size-budget-bytes: 1024 */
// Keeps the list of this browser and that of the signed-in account the same. The key "watchlist-account" remembers what the last
// answer left here: {"account":"7","paths":["/cs2/items/…/"],"quantities":{"/cs2/items/…/":3}}. An item that is on it and no longer on the list was removed here.
const { read } = window.virtualEconomyIndexWatchlist;
// Pages from the cache do not know the account; there it is the one of the last answer.
const page = document.querySelector("[data-watchlist-account]");
const { address, shown } = page?.dataset ?? { address: "/account/watchlist/?handler=Account" };
const pathsOf = (entries) => entries.map(({ path }) => path);
const quantitiesOf = (entries) => Object.fromEntries(entries.filter(({ quantity }) => quantity).map(({ path, quantity }) => [path, quantity]));

const readKnown = () => {
  try {
    const known = JSON.parse(localStorage.getItem("watchlist-account"));
    if (known.account === (page ? page.dataset.account : known.account)) return { account: known.account, paths: known.paths, quantities: known.quantities ?? {} };
  } catch {
    // Nothing readable: as the first time.
  }
  return { account: page?.dataset.account, paths: [], quantities: {} };
};
const writeKnown = (account, paths, quantities) => localStorage.setItem("watchlist-account", JSON.stringify({ account, paths, quantities }));

let isFirst = true;
const save = async () => {
  const entries = read();
  const known = readKnown();
  const response = await fetch(address, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ version: 1, entries, known: known.paths, knownQuantities: known.quantities }),
  });
  if (!response.ok) return;
  const answer = await response.json();
  // A star pressed in the meantime has its own save waiting; it must know what this one sent.
  if (JSON.stringify(read()) !== JSON.stringify(entries)) {
    return writeKnown(known.account, [...new Set([...known.paths, ...pathsOf(entries)])], { ...known.quantities, ...quantitiesOf(entries) });
  }
  localStorage.setItem("watchlist", JSON.stringify(answer));
  writeKnown(known.account, pathsOf(answer.entries), quantitiesOf(answer.entries));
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
