/* size-budget-bytes: 512 */
// The bar over a stage is clear until the page moves under it. Below 48rem it hides on scroll down and shows on scroll up,
// never while something in it is open.
const root = document.documentElement;
const header = document.querySelector(".site-header");
const narrow = matchMedia("(width < 48rem)");
let lastPosition = scrollY;
const follow = () => {
  const position = scrollY;
  root.toggleAttribute("data-header-scrolled", position > 44);
  if (!narrow.matches || header?.querySelector("details[open]")) root.removeAttribute("data-header-hidden");
  else if (Math.abs(position - lastPosition) > 4) root.toggleAttribute("data-header-hidden", position > lastPosition && position > 60);
  lastPosition = position;
};
root.toggleAttribute("data-header-script", true);
follow();
addEventListener("scroll", follow, { passive: true });
