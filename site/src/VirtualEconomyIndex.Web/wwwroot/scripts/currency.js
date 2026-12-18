/* size-budget-bytes: 2048 */
const root = document.documentElement;
const blocks = document.querySelectorAll('[data-enhance="currency"]');
const symbols = { USD: ["$", 0], EUR: ["€", 0], GBP: ["£", 0], PLN: ["zł", 2], DKK: ["kr", 1], SEK: ["kr", 1], NOK: ["kr", 1] };
const originals = new Map();
let rates;
const cookie = () => (document.cookie.match(/(?:^|; )display-currency=([A-Z]{3})/) || [])[1] || "USD";
const format = (amount, code) => {
  const size = Math.abs(amount);
  const digits = new Intl.NumberFormat("en-US", size && size < 0.01 ? { maximumSignificantDigits: 4 } : size < 10000 ? { minimumFractionDigits: 2, maximumFractionDigits: 2 } : { maximumFractionDigits: 0 }).format(size);
  const [symbol, placement] = symbols[code] || [code, 2];
  const text = placement == 2 ? `${digits} ${symbol}` : placement ? `${symbol} ${digits}` : symbol + digits;
  return (amount < 0 && /[1-9]/.test(digits) ? "\u2212" : "") + text;
};
const load = () => (rates ||= fetch("/data/exchange-rates.json").then((response) => response.json()).then((data) => (data.base == "USD" ? data.rates : {})));
const restore = () => {
  for (const [element, [text, title]] of originals) {
    element.textContent = text;
    if (title === null) element.removeAttribute("title");
    else element.title = title;
    element.removeAttribute("data-currency-converted");
    element.style.minWidth = "";
    if (!element.getAttribute("style")) element.removeAttribute("style");
  }
  originals.clear();
  for (const note of document.querySelectorAll("[data-currency-note]")) note.remove();
};
const convert = (code, rate) => {
  let first = true;
  for (const element of document.querySelectorAll("[data-currency-amount]")) {
    const amount = parseFloat(element.dataset.currencyAmount);
    if (isNaN(amount)) continue;
    originals.set(element, [element.textContent, element.getAttribute("title")]);
    element.style.minWidth = element.getBoundingClientRect().width + "px";
    element.dataset.currencyConverted = "";
    element.title = element.textContent;
    element.textContent = format(amount * rate, code);
    if (first) {
      const note = blocks[0].querySelector(".currency-selector__note").cloneNode(true);
      note.hidden = false;
      note.dataset.currencyNote = "";
      element.after(note);
      first = false;
    }
  }
};
let latest = 0;
const apply = async (wanted) => {
  const ticket = ++latest;
  let code = "USD";
  if (wanted != "USD") {
    try {
      const rate = (await load())[wanted];
      if (ticket != latest) return;
      restore();
      if (rate > 0) {
        convert(wanted, rate);
        code = wanted;
      }
    } catch {
      rates = null;
      restore();
    }
  } else restore();
  if (ticket != latest) return;
  for (const block of blocks) {
    block.querySelector(".currency-selector__current").textContent = code;
    for (const button of block.querySelectorAll("[data-currency]")) button.setAttribute("aria-pressed", button.dataset.currency == code);
  }
};
document.addEventListener("click", ({ target }) => {
  const choice = target.closest("[data-currency]");
  if (!choice || !choice.closest('[data-enhance="currency"]')) return;
  document.cookie = `display-currency=${choice.dataset.currency};max-age=31536000;path=/;samesite=lax`;
  apply(choice.dataset.currency);
});
if (blocks.length) {
  await apply(cookie());
  for (const block of blocks) block.dataset.ready = "";
}
