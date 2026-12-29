/* size-budget-bytes: 1024 */
// "Keep these items" puts the inventory on the watchlist of this browser and opens it. An item that is there already gets the new number.
const { read, write } = window.virtualEconomyIndexWatchlist;
for (const section of document.querySelectorAll('[data-enhance="keep-items"]')) {
  const items = JSON.parse(section.dataset.items);
  section.hidden = !items.length;
  section.querySelector("[data-keep]").addEventListener("click", () => {
    const entries = new Map(read().map((entry) => [entry.path, entry]));
    const addedAt = new Date().toISOString();
    for (const [path, quantity] of items) entries.set(path, { addedAt, ...entries.get(path), path, quantity });
    if (write([...entries.values()])) location.assign(document.querySelector("[data-watchlist]").href);
  });
}
