/* size-budget-bytes: 512 */
// Inside the frame of another site only this page may be shown: everything else opens in a tab of its own.
if (self !== top) {
  const leave = (element, address) => {
    if (new URL(address, location.href).pathname !== location.pathname) element.target = "_blank";
  };
  document.addEventListener("click", ({ target }) => {
    const link = target.closest("a[href]");
    if (link) leave(link, link.href);
  }, true);
  document.addEventListener("submit", ({ target }) => leave(target, target.action), true);
}
