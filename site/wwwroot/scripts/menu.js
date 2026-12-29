/* size-budget-bytes: 1024 */
const selector = 'details[data-enhance="menu"]';

// A click anywhere (a summary click included) closes every open menu except the one that was clicked.
document.addEventListener("click", (event) => {
  const clicked = event.target instanceof Element ? event.target.closest(selector) : null;
  for (const menu of document.querySelectorAll(selector + "[open]")) {
    if (menu !== clicked) menu.open = false;
  }
});

// The open search is ready to type in.
document.querySelector(".header-search")?.addEventListener("toggle", ({ target }) => target.open && target.querySelector("input").focus());

// Escape closes the open menu and gives the focus back to its summary.
document.addEventListener("keydown", (event) => {
  if (event.key !== "Escape") return;
  const menu = document.querySelector(selector + "[open]");
  if (!menu) return;
  menu.open = false;
  menu.querySelector("summary")?.focus();
});
