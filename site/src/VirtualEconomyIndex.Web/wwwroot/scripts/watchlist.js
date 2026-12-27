/* size-budget-bytes: 2048 */
// Sends the list this browser keeps to the page's own address and puts the answer, the same items with prices, on the page. It also
// keeps how many the visitor owns of each.
const { read, write } = window.virtualEconomyIndexWatchlist;
const list = document.querySelector("[data-watchlist-page]");
const failed = document.querySelector("[data-watchlist-failed]");
const maximum = Number(list.dataset.maximumQuantity);
const amountsOf = (entries) => entries.filter(({ quantity }) => quantity).map(({ path, quantity }) => `${path} ${quantity}`).join();
let latest = 0;
let amounts;
let timer;

// Only the totals and the numbers change, so nothing moves under the finger; the order is right again at the next visit.
const update = (answer) => {
  const totals = answer.querySelector("[data-totals]");
  const old = list.querySelector("[data-totals]");
  if (!totals || !old) return false;
  old.replaceWith(totals);
  const fields = new Map([...answer.querySelectorAll("[data-quantity]")].map((field) => [field.dataset.quantity, field]));
  for (const field of list.querySelectorAll("[data-quantity]")) {
    const fresh = fields.get(field.dataset.quantity);
    if (!fresh || fresh.innerHTML === field.innerHTML) continue;
    const step = field.contains(document.activeElement) && document.activeElement.dataset.step;
    field.replaceWith(fresh);
    if (step) (fresh.querySelector(`[data-step="${step}"]`) ?? fresh.querySelector("button")).focus({ preventScroll: true });
  }
  return true;
};

// A removed item stays until the next visit, so that it can be starred again; only a new item or number needs the server.
const refresh = async () => {
  const entries = read();
  const shown = new Set([...list.querySelectorAll("button[data-watch]")].flatMap(({ dataset }) => [dataset.watch, dataset.watchAlias]));
  const isShown = entries.every(({ path }) => shown.has(path));
  if (isShown && (amounts ?? "") === amountsOf(entries)) return;
  const request = ++latest;
  list.setAttribute("aria-busy", "true");
  try {
    const response = await fetch(location.pathname, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ version: 1, entries }),
    });
    if (!response.ok) throw new Error(response.status);
    const answer = document.createElement("template");
    answer.innerHTML = await response.text();
    if (request !== latest) return;
    const isFirstNumber = amounts === "" && amountsOf(entries);
    if (!isShown || !update(answer.content)) {
      list.replaceChildren(answer.content);
      if (isFirstNumber) scrollTo({ top: 0, behavior: "smooth" });
    }
    amounts = amountsOf(entries);
    failed.hidden = true;
    // Back from switching the emails on or off: show that it worked.
    if (/[?&]emails=/.test(location.search)) {
      list.querySelector("[data-move-emails]")?.scrollIntoView({ block: "center" });
      history.replaceState(null, "", location.pathname);
    }
    list.dispatchEvent(new Event("stage-added", { bubbles: true }));
  } catch {
    if (request === latest) failed.hidden = false;
  }
  if (request === latest) list.removeAttribute("aria-busy");
};

const setQuantity = ({ dataset }, quantity) => {
  const entries = read();
  let entry = entries.find(({ path }) => path === dataset.quantity || path === dataset.quantityAlias);
  if (!entry) entries.push((entry = { path: dataset.quantity, addedAt: new Date().toISOString() }));
  if (quantity > 0) entry.quantity = Math.min(quantity, maximum);
  else delete entry.quantity;
  write(entries);
};

// "1,200", "10k" and "2.5m", as players write amounts.
const parse = (text) => {
  const [, number, unit] = text.trim().toLowerCase().match(/^([\d.,\s]*)([kmb]?)$/) ?? [];
  if (number === undefined) return NaN;
  return unit ? Math.round(parseFloat(number.replace(",", ".")) * { k: 1e3, m: 1e6, b: 1e9 }[unit]) : Number(number.replace(/\D/g, "") || 0);
};

list.addEventListener("click", ({ target }) => {
  const button = target.closest("[data-step]");
  if (!button) return;
  const field = button.closest("[data-quantity]");
  const input = field.querySelector("input");
  const quantity = (input ? parse(input.value) || 0 : 0) + Number(button.dataset.step);
  if (input) input.value = quantity.toLocaleString("en-US");
  setQuantity(field, quantity);
});
list.addEventListener("change", ({ target }) => {
  const field = target.closest("[data-quantity]");
  if (!field) return;
  const quantity = parse(target.value);
  if (Number.isNaN(quantity)) target.value = target.defaultValue;
  else setQuantity(field, quantity);
});
list.addEventListener("keydown", ({ key, target }) => {
  if (key === "Enter" && target.matches("[data-quantity] input")) target.blur();
});

// The server learns what is on the list only when the visitor asks for emails about it.
list.addEventListener("submit", ({ target }) => {
  if (target.elements.paths) target.elements.paths.value = read().map(({ path }) => path).join(" ");
});

// Pressing plus ten times asks once.
const refreshSoon = () => {
  clearTimeout(timer);
  timer = setTimeout(refresh, 250);
};
refresh();
document.addEventListener("watchlist-changed", refreshSoon);
["storage", "pageshow"].forEach((name) => addEventListener(name, refresh));
