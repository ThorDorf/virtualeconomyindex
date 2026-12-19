/* size-budget-bytes: 1536 */
const root = document.documentElement;
const button = document.querySelector('[data-enhance="header-menu"]');
const drawer = document.querySelector("dialog.navigation-drawer:not([data-style-guide-open])");

// The menu button opens the drawer; Escape is native; the close button and a click on the backdrop close it.
if (button && drawer) {
  button.addEventListener("click", (event) => {
    event.preventDefault();
    drawer.showModal();
  });
  // The dialog has no padding, so a click whose target is the dialog itself is a click on the backdrop.
  drawer.addEventListener("click", ({ target }) => {
    if (target === drawer || target.closest("[data-drawer-close]")) drawer.close();
  });
  drawer.addEventListener("close", () => button.focus());
}

// The style guide shows the drawer open without a modal.
for (const sample of document.querySelectorAll("dialog[data-style-guide-open]")) sample.show();

// Below 48rem the header hides on scroll down and shows on scroll up.
const narrow = matchMedia("(width < 48rem)");
let lastPosition = scrollY;
addEventListener("scroll", () => {
  const position = scrollY;
  if (narrow.matches && Math.abs(position - lastPosition) > 4) {
    if (position > lastPosition && position > 56) root.setAttribute("data-header-hidden", "");
    else root.removeAttribute("data-header-hidden");
  } else if (!narrow.matches) root.removeAttribute("data-header-hidden");
  lastPosition = position;
}, { passive: true });
