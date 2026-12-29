/* size-budget-bytes: 6144 */
// A tool changes in place: a link to another state of the tool, or a field that changes, loads that state from the server and
// brings the parts of the page that carry an id and data-part up to date. What stays the same is not touched, so that columns grow,
// numbers count and pictures don't flicker. One change is loaded at a time, so that quick taps all count.
const waiting = [];
let isRunning = false;
const isStill = matchMedia("(prefers-reduced-motion: reduce)");
const digits = /\d[\d,]*(?:\.\d+)?/;

// A number inside data-roll counts to its new value, from wherever it is now.
const rolls = new WeakMap();
const valueOf = (text) => (/^[−-]/.test(text) ? -1 : 1) * Number(text.match(digits)[0].replaceAll(",", ""));
const shapeOf = (text) => text.replace(digits, "").replace(/^[+−-]/, "");
const roll = (node, text) => {
  cancelAnimationFrame(rolls.get(node));
  const before = node.data;
  if (isStill.matches || !digits.test(before) || !digits.test(text) || shapeOf(before) !== shapeOf(text)) {
    node.data = text;
    return;
  }
  const [from, to] = [valueOf(before), valueOf(text)];
  const decimals = text.match(digits)[0].split(".")[1]?.length ?? 0;
  const format = { minimumFractionDigits: decimals, maximumFractionDigits: decimals };
  const start = performance.now();
  const step = (now) => {
    const part = Math.min(1, Math.max(0, now - start) / 420);
    if (part === 1) {
      node.data = text;
      return;
    }
    const value = to + (from - to) * (1 - part) ** 3;
    const shown = text.replace(digits, Math.abs(value).toLocaleString("en-US", format));
    node.data = /^[+−-]/.test(text) ? (value < 0 ? "−" : "+") + shown.slice(1) : shown;
    rolls.set(node, requestAnimationFrame(step));
  };
  rolls.set(node, requestAnimationFrame(step));
};

// Makes one element equal to its new version. The field in use stays as it is: a slider would drop out of the hand.
const update = (old, next, field) => {
  if (old === field) return;
  if (old.nodeType !== next.nodeType || old.nodeName !== next.nodeName || (old.hasAttribute?.("data-replace") && !old.isEqualNode(next))) {
    old.replaceWith(next);
    next.dispatchEvent(new Event("calculator-answer", { bubbles: true }));
    return;
  }
  if (old.nodeType !== Node.ELEMENT_NODE) {
    if (old.data === next.data) return;
    if (old.parentElement.closest("[data-roll]")) roll(old, next.data);
    else old.data = next.data;
    return;
  }
  for (const { name } of [...old.attributes]) if (!next.hasAttribute(name) && name !== "style") old.removeAttribute(name);
  for (const { name, value } of next.attributes) if (old.getAttribute(name) !== value) old.setAttribute(name, value);
  if (old.matches("input")) old.value = next.getAttribute("value") ?? "";
  const children = [...old.childNodes];
  const wanted = [...next.childNodes];
  wanted.forEach((child, index) => (children[index] ? update(children[index], child, field) : old.append(child)));
  children.slice(wanted.length).forEach((child) => child.remove());
};

// The part of a slider behind its handle is filled.
const fill = (slider) => slider.style.setProperty("--filled", `${(100 * (slider.value - slider.min)) / (slider.max - slider.min || 1)}%`);
const fillAll = () => document.querySelectorAll(".tool .slider").forEach(fill);

// The price beside a slider moves with the finger; the same steps as ToolPriceScale on the server.
const showPrice = (slider) => {
  const cents = 3 * 100000 ** (slider.value / 1000);
  const step = cents < 1000 ? 1 : cents < 10000 ? 10 : cents < 100000 ? 100 : 1000;
  const price = ((Math.round(cents / step) * step) / 100).toFixed(2);
  document.getElementById(slider.name.replace(/-at$/, "")).value = price;
  slider.setAttribute("aria-valuetext", `$${price}`);
};

const swap = (page, field) => {
  const places = new Map([...document.querySelectorAll("[data-keep-scroll]")].map((row) => [row.id, [row.dataset.keepScroll, row.scrollLeft]]));
  const focused = document.activeElement;
  for (const part of document.querySelectorAll("[data-part]")) {
    if (!part.isConnected) continue;
    const next = page.getElementById(part.id);
    if (next) update(part, next.cloneNode(true), field);
    else part.replaceChildren();
  }
  for (const [id, [key, left]] of places) {
    const row = document.getElementById(id);
    if (row) row.scrollLeft = row.dataset.keepScroll === key ? left : 0;
  }
  // A chosen item ends the search.
  const search = document.getElementById("tool-strip-search");
  if (search && search !== field) search.value = page.getElementById(search.id)?.value ?? "";
  if (!focused.isConnected) document.getElementById(focused.id)?.focus({ preventScroll: true });
  fillAll();
  document.dispatchEvent(new Event("calculator-changed"));
  const status = document.querySelector("[data-status]");
  if (status) status.textContent = page.querySelector("[data-status]")?.textContent ?? "";
  document.title = page.title;
};

const load = async (address, field) => {
  try {
    const response = await fetch(address);
    // Too many changes in a minute: the last one is asked again a little later.
    if (response.status === 429) {
      await new Promise((resolve) => setTimeout(resolve, 4000));
      if (!waiting.length) await load(address, field);
      return;
    }
    if (!response.ok) throw new Error(String(response.status));
    const page = new DOMParser().parseFromString(await response.text(), "text/html");
    swap(page, field);
    // The address differs from the requested one when the server redirects to a shorter form.
    history.replaceState(history.state, "", response.url);
  } catch {
    location.href = address;
  }
};

const addressOf = ({ form, link, href }) => {
  if (form) return new URL("?" + new URLSearchParams(new FormData(form)), location.href);
  // An earlier tap has changed the links, so the address is read when its turn comes.
  return new URL(document.getElementById(link)?.getAttribute("href") ?? href, location.href);
};

const run = async (change) => {
  waiting.push(change);
  if (isRunning) return;
  isRunning = true;
  while (waiting.length) {
    const next = waiting.shift();
    // Of several changes of one form only the last counts.
    if (next.form && waiting.some((later) => later.form === next.form)) continue;
    await load(addressOf(next), next.field);
  }
  isRunning = false;
};

document.addEventListener("click", (event) => {
  const link = event.target.closest?.('[data-part] a[href^="?"]');
  if (!link || event.button || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
  event.preventDefault();
  run({ link: link.id, href: link.getAttribute("href") });
});

// A slider in the hand gets an answer on its way, three times a second; words and numbers once the typing stops.
let timer;
let last = 0;
const formOf = (event) => event.target.closest?.("form[data-enhance='calculator'], .tool-strip__search");
document.addEventListener("input", (event) => {
  const form = formOf(event);
  if (!form) return;
  const field = event.target;
  const isSlider = field.type === "range";
  if (field.matches(".slider")) fill(field);
  if (field.matches("[data-prices]")) showPrice(field);
  clearTimeout(timer);
  timer = setTimeout(() => {
    last = performance.now();
    run({ form, field });
  }, isSlider ? Math.max(0, last + 330 - performance.now()) : 250);
});
document.addEventListener("submit", (event) => {
  const form = formOf(event);
  if (!form) return;
  event.preventDefault();
  clearTimeout(timer);
  run({ form, field: document.activeElement });
});

fillAll();
// A page elsewhere links to a state behind #, so that search engines see one address.
if (/^#i1=/.test(location.hash)) run({ href: "?" + location.hash.slice(1) });
