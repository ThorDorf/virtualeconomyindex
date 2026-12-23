/* size-budget-bytes: 1536 */
// The next question without a new page: while a visitor thinks, the page behind each answer and its pictures are fetched.
// A failed request opens the page itself.
const pages = new Map();
const read = (address, isShown) => {
  if (!pages.has(address)) {
    pages.set(address, fetch(address, { headers: isShown ? { "X-Question-Shown": "1" } : {} }).then(async (response) => {
      const play = response.ok && new DOMParser().parseFromString(await response.text(), "text/html").querySelector("#play");
      if (!play) throw new Error(address);
      for (const image of play.querySelectorAll(".item-stage img")) {
        const ahead = new Image();
        ahead.sizes = image.sizes;
        ahead.srcset = image.srcset;
        ahead.src = image.src;
      }
      return play;
    }));
  }
  return pages.get(address);
};
const addressOf = (button) => {
  const fields = new URLSearchParams(new FormData(button.form));
  fields.append(button.name, button.value);
  return button.form.action.split("#")[0] + "?" + fields;
};
const prepare = () => {
  // One of the two requests says that this question was reached, for the counter of answered questions.
  document.querySelectorAll("#play .price-duel__button").forEach((button, index) => read(addressOf(button), index === 0).catch(() => {}));
};
document.addEventListener("submit", async (event) => {
  const button = event.submitter;
  if (!button?.matches(".price-duel__button")) return;
  event.preventDefault();
  const address = addressOf(button);
  const isKeyboard = button.matches(":focus-visible");
  try {
    const next = await read(address);
    document.querySelector("#play").replaceWith(next);
  } catch {
    location.href = address;
    return;
  }
  pages.clear();
  history.replaceState(null, "", address);
  document.querySelector("#play-status").textContent = document.querySelector("#play [data-outcome]").textContent;
  if (isKeyboard) document.querySelector(`#play .price-duel__button[value$="${button.value.slice(-1)}"], #play .item-stage__button`)?.focus();
  dispatchEvent(new Event("content-replaced"));
  prepare();
});
prepare();
