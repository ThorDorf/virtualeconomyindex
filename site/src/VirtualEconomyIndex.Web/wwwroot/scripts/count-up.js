/* size-budget-bytes: 1536 */
// The price moves from the last one to the new one. The new price is already in the page; the text ends exactly as it was.
const duration = 700;
const run = () => {
  if (matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  for (const card of document.querySelectorAll('[data-enhance="count-up"]')) {
    const number = card.querySelector(".price-display__value");
    const from = Number(card.dataset.countFrom);
    const to = Number(card.dataset.countTo);
    const text = number.textContent;
    // The amount inside the text, such as 12.50 in "$12.50" and 1,250 in "1,250 gp"; what stands around it stays.
    const amount = /\d[\d,]*(\.\d+)?/;
    // "20g 89s 60c" is one price in three numbers: it does not count.
    if (/\d\D+\d/.test(text.replace(/[,.]/g, ""))) continue;
    const decimals = (text.match(amount)?.[1]?.length ?? 1) - 1;
    const digits = { minimumFractionDigits: decimals, maximumFractionDigits: decimals };
    let start;
    const step = (now) => {
      start ??= now;
      const time = Math.min((now - start) / duration, 1);
      number.textContent = time < 1 ? text.replace(amount, (from + (to - from) * (1 - (1 - time) ** 3)).toLocaleString("en-US", digits)) : text;
      if (time < 1) requestAnimationFrame(step);
    };
    step(performance.now());
  }
};
run();
addEventListener("content-replaced", run);
