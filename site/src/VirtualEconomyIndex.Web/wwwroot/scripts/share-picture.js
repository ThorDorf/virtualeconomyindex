/* size-budget-bytes: 1280 */
// A phone sends the picture itself through its own list of apps; a computer puts it on the clipboard, ready to paste into a chat.
// Without the script the picture can still be saved.
for (const actions of document.querySelectorAll('[data-enhance="share-picture"]')) {
  const send = actions.querySelector("[data-send]");
  const copy = actions.querySelector("[data-copy]");
  const copyLink = actions.querySelector("[data-copy-link]");
  const { picture, shareText, shareUrl } = actions.dataset;
  const say = (button) => {
    const label = button.textContent;
    button.textContent = button.dataset.copiedText;
    setTimeout(() => {
      button.textContent = label;
    }, 2000);
  };
  if (copyLink && navigator.clipboard) {
    copyLink.hidden = false;
    copyLink.addEventListener("click", () => navigator.clipboard.writeText(new URL(shareUrl, location.href)).then(() => say(copyLink), () => {}));
  }
  fetch(picture)
    .then(async (response) => {
      if (!response.ok) return;
      const blob = await response.blob();
      const files = [new File([blob], "my-steam-items.png", { type: blob.type })];
      if (matchMedia("(pointer: coarse)").matches && navigator.canShare?.({ files })) {
        send.hidden = false;
        send.addEventListener("click", () => navigator.share({ files, text: `${shareText} ${new URL(shareUrl, location.href)}` }).catch(() => {}));
      } else if (navigator.clipboard?.write && window.ClipboardItem) {
        copy.hidden = false;
        copy.addEventListener("click", async () => {
          try {
            await navigator.clipboard.write([new ClipboardItem({ [blob.type]: blob })]);
          } catch {
            return;
          }
          say(copy);
        });
      }
    })
    .catch(() => {});
}
