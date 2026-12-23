/* size-budget-bytes: 400 */
for (const button of document.querySelectorAll('[data-enhance="copy-text"]')) {
  const label = button.textContent;
  button.hidden = false;
  button.addEventListener("click", async () => {
    const source = document.getElementById(button.dataset.copies);
    try {
      await navigator.clipboard.writeText((source.value ?? source.textContent).trim());
    } catch {
      return;
    }
    button.textContent = button.dataset.copiedText;
    setTimeout(() => (button.textContent = label), 2000);
  });
}
