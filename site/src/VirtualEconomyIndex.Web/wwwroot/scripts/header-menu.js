/* size-budget-bytes: 512 */
// Below 48rem the header hides on scroll down and shows on scroll up, never while its menu is open.
const root = document.documentElement;
const menu = document.querySelector(".site-header .games-menu");
const narrow = matchMedia("(width < 48rem)");
let lastPosition = scrollY;
addEventListener("scroll", () => {
  const position = scrollY;
  if (!narrow.matches || menu?.open) root.removeAttribute("data-header-hidden");
  else if (Math.abs(position - lastPosition) > 4) root.toggleAttribute("data-header-hidden", position > lastPosition && position > 56);
  lastPosition = position;
}, { passive: true });
