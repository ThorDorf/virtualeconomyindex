/* size-budget-bytes: 1536 */
// The two buttons move the row by whole items, and a price counts up the first time its item comes into view.
const duration = 800;
const still = matchMedia("(prefers-reduced-motion: reduce)");
const amount = /\d[\d,]*(\.\d+)?/;

const count = (price) => {
  const text = price.textContent;
  const [digits, decimals = ""] = text.match(amount) ?? [];
  if (!digits) return;
  const to = Number(digits.replaceAll(",", ""));
  const places = Math.max(decimals.length - 1, 0);
  const format = { minimumFractionDigits: places, maximumFractionDigits: places };
  let start;
  const step = (now) => {
    start ??= now;
    const time = Math.min((now - start) / duration, 1);
    price.textContent = time < 1 ? text.replace(amount, (to * (1 - (1 - time) ** 4)).toLocaleString("en-US", format)) : text;
    if (time < 1) requestAnimationFrame(step);
  };
  requestAnimationFrame(step);
};

for (const deck of document.querySelectorAll('[data-enhance="item-deck"]')) {
  const row = deck.querySelector(".item-deck__items");
  const steps = deck.querySelectorAll("[data-deck-step]");
  const update = () => steps.forEach((button) => {
    button.hidden = button.dataset.deckStep < 0 ? row.scrollLeft < 8 : row.scrollLeft + row.clientWidth > row.scrollWidth - 8;
  });
  steps.forEach((button) => button.addEventListener("click", () => {
    const width = row.firstElementChild.offsetWidth;
    row.scrollBy({ left: button.dataset.deckStep * Math.max(Math.floor(row.clientWidth / width), 1) * width, behavior: still.matches ? "auto" : "smooth" });
  }));
  row.addEventListener("scroll", update, { passive: true });
  update();
  if (still.matches) continue;
  const seen = new IntersectionObserver((entries) => entries.filter((entry) => entry.isIntersecting).forEach((entry) => {
    seen.unobserve(entry.target);
    count(entry.target);
  }), { threshold: 0.9 });
  deck.querySelectorAll("[data-deck-price]").forEach((price) => seen.observe(price));
}
