/* size-budget-bytes: 2048 */
// The watchlist lives in this browser under the key "watchlist": {"version":1,"entries":[{"path":"/cs2/items/…/","addedAt":"…","quantity":3}]}.
// The quantity is how many the visitor owns; an item that is only followed has none.
// This script shows the stars, marks what is watched and keeps the count in the header. Nothing is stored before a star is pressed.
const link = document.querySelector("[data-watchlist]");
const { maximum, address, textWatch, textWatching, textCard, textAdded, textRemoved, textFull, textBlocked, accountScript } = link.dataset;
const count = link.querySelector("[data-watchlist-count]");
const region = document.getElementById("toast-region");
const canBeWatched = new RegExp(address);
const removed = new Map();
let timer;

const read = () => {
  try {
    const { version, entries } = JSON.parse(localStorage.getItem("watchlist"));
    return version === 1 ? entries.filter((entry) => typeof entry?.path === "string" && Date.parse(entry.addedAt)) : [];
  } catch {
    return [];
  }
};

const write = (entries) => {
  try {
    localStorage.setItem("watchlist", JSON.stringify({ version: 1, entries }));
  } catch {
    say(textBlocked);
    return false;
  }
  paint();
  document.dispatchEvent(new Event("watchlist-changed"));
  // A browser that shares its list with an account saves a star at once, so that the emails about the list know it.
  if (localStorage.getItem("watchlist-account")) import(accountScript);
  return true;
};

// The default version of an item can be watched under its own address and under that of the item.
const addressesOf = ({ dataset }) => [dataset.watch, dataset.watchAlias].filter(Boolean);

const paint = () => {
  const watched = new Set(read().map(({ path }) => path));
  count.textContent = watched.size;
  count.hidden = !watched.size;
  for (const button of document.querySelectorAll("button[data-watch]")) {
    const isWatched = addressesOf(button).some((path) => watched.has(path));
    button.setAttribute("aria-pressed", isWatched);
    button.querySelector("use")?.setAttribute("href", `/images/icons.svg#star${isWatched ? "-filled" : ""}`);
    const label = button.querySelector("[data-watch-label]");
    if (label) label.textContent = isWatched ? button.dataset.textWatching ?? textWatching : button.dataset.textWatch ?? textWatch;
    button.dataset.ready = "";
  }
};

// Cards are the same on every page and come from the cache, so their star is added here.
const addStars = () => {
  for (const card of document.querySelectorAll(".item-card, [data-watch-card]")) {
    const target = card.querySelector(".item-card__link");
    const path = card.dataset.watchCard ?? target?.pathname;
    if (!path || !canBeWatched.test(path) || card.querySelector("button[data-watch]")) continue;
    const button = document.createElement("button");
    button.type = "button";
    button.className = "watch-star";
    button.dataset.watch = path;
    button.dataset.watchAlias = card.dataset.watchAlias ?? "";
    button.setAttribute("aria-label", textCard.replace("{0}", card.dataset.watchName ?? target.textContent));
    button.innerHTML = '<svg class="icon icon--20" width="20" height="20" aria-hidden="true" focusable="false"><use/></svg>';
    card.append(button);
  }
  paint();
};

const say = (text, address) => {
  const message = document.createElement(address ? "a" : "span");
  message.className = "toast";
  message.textContent = text;
  if (address) message.href = address;
  // An open dialog covers the page and silences it, so the message goes inside.
  (document.querySelector("dialog[open]") ?? document.body).append(region);
  region.replaceChildren(message);
  hideLater();
};
const hideLater = () => {
  clearTimeout(timer);
  timer = setTimeout(() => region.replaceChildren(), 5000);
};
["pointerover", "focusin"].forEach((name) => region.addEventListener(name, () => clearTimeout(timer)));
["pointerout", "focusout"].forEach((name) => region.addEventListener(name, hideLater));

document.addEventListener("click", (event) => {
  const button = event.target.closest("button[data-watch]");
  if (!button) return;
  const path = button.dataset.watch;
  const entries = read();
  const others = entries.filter((entry) => !addressesOf(button).includes(entry.path));
  const isNew = others.length === entries.length;
  if (isNew && entries.filter(({ quantity }) => !quantity).length >= maximum) return say(textFull, link.pathname);
  // A star pressed by mistake and pressed again keeps the day the item was added.
  if (isNew) others.push(removed.get(path) ?? { path, addedAt: new Date().toISOString() });
  else removed.set(path, { ...entries.find((entry) => !others.includes(entry)), path });
  if (!write(others)) return;
  if (isNew) say(textAdded, link.pathname);
  else say(textRemoved);
});

window.virtualEconomyIndexWatchlist = { read, write };
addStars();
["calculator-answer", "stage-added"].forEach((name) => document.addEventListener(name, addStars));
// Another tab, or the back button, may bring an older picture of the list.
["storage", "pageshow"].forEach((name) => addEventListener(name, paint));
