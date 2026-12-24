/* size-budget-bytes: 1024 */
// Orders the swatches by colour or by price; every swatch glides to its new place.
const still = matchMedia("(prefers-reduced-motion: reduce)");
for (const wall of document.querySelectorAll('[data-enhance="colour-wall"]')) {
  const list = wall.querySelector("ul");
  const byColour = [...list.children];
  const byPrice = [...byColour].sort((first, second) => second.dataset.price - first.dataset.price);
  const buttons = wall.querySelectorAll("button[data-order]");
  for (const button of buttons) {
    button.addEventListener("click", () => {
      const before = byColour.map((item) => item.getBoundingClientRect());
      list.append(...(button.dataset.order === "price" ? byPrice : byColour));
      for (const other of buttons) other.setAttribute("aria-pressed", other === button);
      if (still.matches) return;
      byColour.forEach((item, position) => {
        const now = item.getBoundingClientRect();
        const move = `translate(${before[position].x - now.x}px, ${before[position].y - now.y}px)`;
        item.animate([{ transform: move }, { transform: "none" }], { duration: 600, easing: "cubic-bezier(0.2, 0, 0, 1)" });
      });
    });
  }
  wall.querySelector('[role="group"]').hidden = false;
}
