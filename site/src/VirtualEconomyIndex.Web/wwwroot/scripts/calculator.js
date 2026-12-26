/* size-budget-bytes: 4096 */
// A tool changes in place: a link to another state of the tool, or a field that changes, loads that state from the server and
// swaps the parts of the page that carry an id and data-part. One change is loaded at a time, so that quick taps all count.
const waiting = [];
let isRunning = false;

// A moved slider stays in the hand, so what stands beside it is brought up to date: where it stood when the server answered, and its price.
const follow = (page, field, address) => {
  const printed = field?.id && page.getElementById(field.id);
  if (printed?.type !== "range") return;
  const reading = printed.getAttribute("aria-valuetext");
  if (reading) field.setAttribute("aria-valuetext", reading);
  const former = field.previousElementSibling;
  if (former?.type === "hidden") former.value = address.searchParams.get(field.name);
};

const swap = (page, field, address) => {
  follow(page, field, address);
  const places = new Map([...document.querySelectorAll("[data-keep-scroll]")].map((row) => [row.id, [row.dataset.keepScroll, row.scrollLeft]]));
  const focused = document.activeElement;
  for (const part of document.querySelectorAll("[data-part]")) {
    // The field in use stays as it is: a slider would drop out of the hand. The parts inside its part change by themselves.
    if (!part.isConnected || (field && part.contains(field))) continue;
    const next = page.getElementById(part.id);
    if (!next) {
      part.replaceChildren();
      continue;
    }
    part.replaceWith(next);
    next.dispatchEvent(new Event("calculator-answer", { bubbles: true }));
  }
  for (const [id, [key, left]] of places) {
    const row = document.getElementById(id);
    if (row?.dataset.keepScroll === key) row.scrollLeft = left;
  }
  if (!focused.isConnected) {
    const again = document.getElementById(focused.id) ?? [...document.querySelectorAll("[data-part] a")].find((link) => link.textContent === focused.textContent);
    again?.focus({ preventScroll: true });
  }
  const status = document.querySelector("[data-status]");
  if (status) status.textContent = page.querySelector("[data-status]")?.textContent ?? "";
  document.title = page.title;
};

const load = async (address, field) => {
  try {
    const response = await fetch(address);
    if (!response.ok) throw new Error(String(response.status));
    swap(new DOMParser().parseFromString(await response.text(), "text/html"), field, address);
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

let timer;
const formOf = (event) => event.target.closest?.("form[data-enhance='calculator'], .tool-strip__search");
document.addEventListener("input", (event) => {
  const form = formOf(event);
  if (!form) return;
  clearTimeout(timer);
  timer = setTimeout(() => run({ form, field: event.target }), 120);
});
document.addEventListener("submit", (event) => {
  const form = formOf(event);
  if (!form) return;
  event.preventDefault();
  clearTimeout(timer);
  run({ form, field: document.activeElement });
});

// A page elsewhere links to a state behind #, so that search engines see one address.
if (/^#i1=/.test(location.hash)) run({ href: "?" + location.hash.slice(1) });

// On a phone the strip repeats the answer while the large one is out of view.
const reminder = document.getElementById("tool-reminder");
const heading = document.querySelector(".tool__heading");
if (reminder && heading) {
  new IntersectionObserver(([entry]) => reminder.toggleAttribute("data-shown", !entry.isIntersecting && entry.boundingClientRect.top < 0)).observe(heading);
}
