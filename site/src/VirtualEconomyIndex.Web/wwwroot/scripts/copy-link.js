/* size-budget-bytes: 768 */
const run = () => {
  for (const button of document.querySelectorAll('[data-enhance="copy-link"][hidden]')) {
    const label = button.textContent;
    let timer;
    button.hidden = false;
    // Inside a form the link carries what its fields say; elsewhere it is the address of the page.
    const address = () => (button.form ? new URL("?" + new URLSearchParams(new FormData(button.form)), button.form.action).href : location.href);
    button.addEventListener("click", async () => {
      try {
        // With words to share, a phone offers its own list of apps and friends.
        if (button.dataset.shareText && navigator.share && matchMedia("(pointer: coarse)").matches) {
          await navigator.share({ text: button.dataset.shareText, url: address() });
          return;
        }
        await navigator.clipboard.writeText(address());
      } catch {
        // The frame of another site allows neither: the page itself opens, where the button works.
        if (self !== top) open(location.href);
        return;
      }
      button.textContent = button.dataset.copiedText;
      clearTimeout(timer);
      timer = setTimeout(() => {
        button.textContent = label;
      }, 2000);
    });
  }
};
run();
addEventListener("content-replaced", run);
