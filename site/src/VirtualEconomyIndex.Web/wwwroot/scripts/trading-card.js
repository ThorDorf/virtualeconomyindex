/* size-budget-bytes: 700 */
// A trading card turns a little with the pointer, at most 8 degrees, and its foil follows the light. Without the script it lies still.
const mostDegrees = 8;
if (!matchMedia("(prefers-reduced-motion: reduce)").matches) {
  document.querySelectorAll('[data-enhance="trading-card"]').forEach((card) => {
    const set = (name, value) => card.style.setProperty("--trading-card-" + name, value);
    card.addEventListener("pointermove", (event) => {
      const box = card.getBoundingClientRect();
      const across = Math.max(0, Math.min(1, (event.clientX - box.left) / box.width));
      const down = Math.max(0, Math.min(1, (event.clientY - box.top) / box.height));
      set("light-x", across * 100 + "%");
      set("light-y", down * 100 + "%");
      set("turn-x", (0.5 - down) * 2 * mostDegrees + "deg");
      set("turn-y", (across - 0.5) * 2 * mostDegrees + "deg");
      set("lit", 1);
    });
    card.addEventListener("pointerleave", () => card.removeAttribute("style"));
  });
}
