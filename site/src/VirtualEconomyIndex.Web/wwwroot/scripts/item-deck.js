/* size-budget-bytes: 1536 */
// The two buttons move the row by whole items.
const still = matchMedia("(prefers-reduced-motion: reduce)");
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
}
