/* size-budget-bytes: 512 */
for (const button of document.querySelectorAll('[data-enhance="copy-link"]')) {
  const label = button.textContent;
  let timer;
  button.hidden = false;
  button.addEventListener("click", async () => {
    try {
      await navigator.clipboard.writeText(location.href);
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
