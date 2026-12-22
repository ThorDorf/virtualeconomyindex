/* size-budget-bytes: 1024 */
// The price moves from the last one to the new one. The new price is already in the page; the text ends exactly as it was.
const duration = 700;
if (!matchMedia("(prefers-reduced-motion: reduce)").matches) {
  for (const card of document.querySelectorAll('[data-enhance="count-up"]')) {
    const number = card.querySelector(".price-display__value");
    const from = Number(card.dataset.countFrom);
    const to = Number(card.dataset.countTo);
    const text = number.textContent;
    const digits = { minimumFractionDigits: 2, maximumFractionDigits: 2 };
    let start;
    const step = (now) => {
      start ??= now;
      const time = Math.min((now - start) / duration, 1);
      number.textContent = time < 1 ? "$" + (from + (to - from) * (1 - (1 - time) ** 3)).toLocaleString("en-US", digits) : text;
      if (time < 1) requestAnimationFrame(step);
    };
    step(performance.now());
  }
}
