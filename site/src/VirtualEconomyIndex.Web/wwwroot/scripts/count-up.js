/* size-budget-bytes: 1792 */
// The price moves from the last one to the new one. The new price is already in the page; the text ends exactly as it was.
const duration = 700;
const run = () => {
  if (matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  for (const card of document.querySelectorAll('[data-enhance="count-up"]')) {
    const number = card.querySelector(".price-display__value");
    const text = number?.textContent;
    if (!text || card.dataset.countFrom === card.dataset.countTo) continue;
    // Another script may show a day of the graph meanwhile, and needs the number this ends at.
    number.dataset.countText = text;
    // The amount inside the text, such as 12.50 in "$12.50" and 1,250 in "1,250 gp"; what stands around it stays.
    const amount = /\d[\d,]*(\.\d+)?/;
    // The page may show another currency than the one of the two numbers, so only their proportion counts.
    const to = Number((text.match(amount)?.[0] ?? "").replaceAll(",", ""));
    const from = (to * card.dataset.countFrom) / card.dataset.countTo;
    if (!Number.isFinite(from)) continue;
    card.dataset.counting = to > from ? "up" : "down";
    const decimals = (text.match(amount)?.[1]?.length ?? 1) - 1;
    const digits = { minimumFractionDigits: decimals, maximumFractionDigits: decimals };
    let start;
    const step = (now) => {
      if (number.closest("[data-reading]")) return card.removeAttribute("data-counting");
      start ??= now;
      const time = Math.min((now - start) / duration, 1);
      number.textContent = time < 1 ? text.replace(amount, (from + (to - from) * (1 - (1 - time) ** 3)).toLocaleString("en-US", digits)) : text;
      if (time < 1) requestAnimationFrame(step);
      else card.removeAttribute("data-counting");
    };
    step(performance.now());
  }
};
run();
addEventListener("content-replaced", run);
