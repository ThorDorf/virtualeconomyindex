/* size-budget-bytes: 1664 */
// Choosing another wear or version loads its page: the price then counts on from the one just seen, green up and red down, and the
// graph stands still. It runs before stage-graph.js, which animates every other opening.
const place = document.querySelector(".item-front__price[data-count-item]");
const number = place?.querySelector(".price-display__value");

const count = (from, to) => {
  const text = number.textContent;
  // The amount inside the text, such as 12.50 in "$12.50" and 1,250 in "1,250 gp"; what stands around it stays.
  const amount = /\d[\d,]*(\.\d+)?/;
  const [shown, fraction = "."] = text.match(amount) ?? [];
  // The page may show another currency than the one of the two numbers, so only their proportion counts.
  const end = Number(shown?.replaceAll(",", ""));
  const begin = (end * from) / to;
  if (!Number.isFinite(begin) || from === to || matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  const digits = { minimumFractionDigits: fraction.length - 1, maximumFractionDigits: fraction.length - 1 };
  const stage = place.closest("[data-stage]");
  // Reading a day of the graph ends the counting; the graph then knows the number to return to.
  number.dataset.countText = text;
  stage.dataset.counted = "";
  place.dataset.counting = to > from ? "up" : "down";
  let start;
  const step = (now) => {
    start ??= now;
    const time = Math.min((now - start) / 700, 1);
    const isRead = stage.hasAttribute("data-reading");
    if (!isRead) number.textContent = time < 1 ? text.replace(amount, (begin + (end - begin) * (1 - (1 - time) ** 3)).toLocaleString("en-US", digits)) : text;
    if (time < 1 && !isRead) requestAnimationFrame(step);
    else delete place.dataset.counting;
  };
  step(performance.now());
};

if (number) {
  const key = "item-front-price";
  const now = { item: place.dataset.countItem, amount: Number(place.dataset.countTo) };
  try {
    const last = JSON.parse(sessionStorage.getItem(key));
    sessionStorage.setItem(key, JSON.stringify(now));
    if (last?.item === now.item) count(last.amount, now.amount);
  } catch {
    // Without storage the price simply stands there.
  }
}
