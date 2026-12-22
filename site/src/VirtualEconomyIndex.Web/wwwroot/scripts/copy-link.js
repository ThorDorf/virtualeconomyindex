/* size-budget-bytes: 512 */
for (const button of document.querySelectorAll('[data-enhance="copy-link"]')) {
  const label = button.textContent;
  let timer;
  button.hidden = false;
  // Inside a form the link carries what its fields say; elsewhere it is the address of the page.
  const address = () => (button.form ? new URL("?" + new URLSearchParams(new FormData(button.form)), button.form.action).href : location.href);
  button.addEventListener("click", async () => {
    try {
      await navigator.clipboard.writeText(address());
    } catch {
      return;
    }
    button.textContent = button.dataset.copiedText;
    clearTimeout(timer);
    timer = setTimeout(() => {
      button.textContent = label;
    }, 2000);
  });
}
