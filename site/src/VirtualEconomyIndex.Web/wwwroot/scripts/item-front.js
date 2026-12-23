/* size-budget-bytes: 768 */
// Choosing another wear or version loads its page: the new price then counts on from the one just seen, not from the start of the graph.
const key = "item-front-price";
const price = document.querySelector(".item-front__price[data-count-item]");
try {
  const last = JSON.parse(sessionStorage.getItem(key));
  if (last?.item === price.dataset.countItem) price.dataset.countFrom = last.amount;
  sessionStorage.setItem(key, JSON.stringify({ item: price.dataset.countItem, amount: price.dataset.countTo }));
} catch {
  // Without storage the price starts where the graph starts.
}
