/* size-budget-bytes: 1280 */
// Every change of the amount or of a currency is worked out at once.
for (const section of document.querySelectorAll('[data-enhance="currency-exchange"]')) {
  const form = section.querySelector("form");
  const amount = form.querySelector("input");
  const result = section.querySelector("[data-result]");
  const swap = section.querySelector("[data-swap]");
  const [have, want] = form.querySelectorAll("select");
  const chosen = (select) => select.selectedOptions[0].dataset;

  // The server rounds the same way.
  const print = (number) =>
    number.toLocaleString("en-US", number >= 1 || number === 0 ? { maximumFractionDigits: number >= 1000 ? 0 : 2 } : { maximumSignificantDigits: 3 });
  const show = () => {
    for (const select of [have, want]) {
      const { picture, tint } = chosen(select);
      const side = select.closest("[data-side]");
      const image = side.querySelector("img");
      // The two grounds never have the same colour.
      side.dataset.itemTint = select === want && tint === chosen(have).tint && tint !== "none" ? (Number(tint) + 6) % 12 : tint;
      // Without a picture of its own a currency must not keep that of the one before.
      if (image) image.style.visibility = picture ? "" : "hidden";
      if (image && picture && image.getAttribute("src") !== picture) {
        image.removeAttribute("srcset");
        image.src = picture;
      }
    }
    const typed = Number.parseFloat(amount.value.replace(",", ".")) || 0;
    result.textContent = print((typed * chosen(have).price) / chosen(want).price);
  };

  form.addEventListener("input", show);
  form.addEventListener("submit", (event) => event.preventDefault());
  amount.addEventListener("focus", () => amount.select());
  swap.addEventListener("click", (event) => {
    event.preventDefault();
    [have.value, want.value] = [want.value, have.value];
    show();
  });
  show();
}
