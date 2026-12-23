/* size-budget-bytes: 700 */
// Two buttons turn a row of cards by as many cards as it shows. Without the script the row is swiped or scrolled.
for (const leaves of document.querySelectorAll('[data-enhance="card-leaves"]')) {
  const row = leaves.firstElementChild;
  const turns = leaves.lastElementChild;
  const [back, on] = turns.children;
  const show = () => {
    turns.hidden = row.scrollWidth <= row.clientWidth + 1;
    back.ariaDisabled = row.scrollLeft < 2;
    on.ariaDisabled = row.scrollLeft + row.clientWidth > row.scrollWidth - 2;
  };
  turns.addEventListener("click", (event) => {
    const button = event.target.closest("button");
    if (button?.ariaDisabled === "false") row.scrollBy({ left: button.value * row.clientWidth, behavior: matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth" });
  });
  row.addEventListener("scroll", show, { passive: true });
  addEventListener("resize", show);
  leaves.dataset.ready = "";
  show();
}
