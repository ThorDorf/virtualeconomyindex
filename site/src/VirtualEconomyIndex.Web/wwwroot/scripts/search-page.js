/* size-budget-bytes: 1536 */
// The answer follows the typing: the page itself is asked again and its answer takes the place of the old one.
const debounceMilliseconds = 180;
const minimumLength = 2;
const form = document.querySelector('[data-enhance="search-page"]');
const input = form.querySelector("input");
const status = document.querySelector("[data-search-status]");
let shown = input.defaultValue.trim();
let timer;
let controller;

const answer = async () => {
  const typed = input.value.trim();
  const text = typed.length < minimumLength ? "" : typed;
  if (text === shown) return;
  controller?.abort();
  controller = new AbortController();
  const { signal } = controller;
  const address = form.action + (text ? `?${new URLSearchParams({ q: text })}` : "");
  try {
    const response = await fetch(address, { signal });
    if (!response.ok) return;
    const page = new DOMParser().parseFromString(await response.text(), "text/html");
    const next = page.querySelector("[data-search-answer]");
    const current = document.querySelector("[data-search-answer]");
    const best = next.querySelector(".search-best");
    const before = current.querySelector(".search-best");
    const isSame = best && before && best.href === before.href;
    const price = next.querySelector("[data-count-to]");
    if (isSame && price) price.dataset.countFrom = price.dataset.countTo;
    if (!isSame) best?.toggleAttribute("data-arriving", true);
    current.replaceWith(next);
    shown = text;
    document.title = page.title;
    history.replaceState(null, "", address);
    status.textContent = (best ?? next.querySelector("p"))?.innerText ?? "";
    dispatchEvent(new Event("content-replaced"));
  } catch (error) {
    if (!signal.aborted) throw error;
  }
};

input.addEventListener("input", () => {
  clearTimeout(timer);
  timer = setTimeout(answer, debounceMilliseconds);
});
form.addEventListener("submit", (event) => {
  event.preventDefault();
  clearTimeout(timer);
  answer();
  // Puts the keyboard of a phone away.
  input.blur();
});
