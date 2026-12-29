/* size-budget-bytes: 3072 */
// The guide: asks a new visitor once, walks through real pages stop by stop, and ends at any moment. Without this script nothing shows.
const template = document.querySelector("#guide");
const offerKey = "guide"; // how many pages have asked, or "done"
const walkKey = "guide-walk"; // the stops and the place in them, for this tab
const read = (storage, key) => { try { return storage.getItem(key); } catch { return "done"; } };
const write = (storage, key, value) => { try { value === null ? storage.removeItem(key) : storage.setItem(key, value); } catch { /* Private window: the guide ends with the page. */ } };
let card = null;
let ring = null;
let target = null;

function show(element) {
  if (!document.querySelector("[data-guide-style]")) {
    const link = Object.assign(document.createElement("link"), { rel: "stylesheet", href: template.dataset.styleSheet, onload: place });
    link.dataset.guideStyle = "";
    document.head.append(link);
  }
  card?.remove();
  card = element;
  document.body.append(card);
}

function close() {
  card?.remove();
  ring?.remove();
  card = ring = target = null;
}

function leave() {
  close();
  write(sessionStorage, walkKey, null);
  write(localStorage, offerKey, "done");
}

// The card stands below what it points at, or above, or at the foot of the window.
function place() {
  if (!target) return;
  const box = target.getBoundingClientRect();
  const foot = innerHeight - (document.querySelector(".foot-bar")?.offsetHeight ?? 0) - 8;
  const top = Math.max(6, box.top - 8);
  const bottom = Math.max(top + 40, Math.min(foot, box.bottom + 8));
  const left = Math.max(4, box.left - 8);
  Object.assign(ring.style, { left: `${left}px`, top: `${top}px`, width: `${Math.min(innerWidth - left - 4, box.width + 16)}px`, height: `${bottom - top}px` });
  const height = card.offsetHeight;
  card.style.top = `${bottom + 12 + height < foot ? bottom + 12 : top - 12 - height > 6 ? top - 12 - height : foot - height - 8}px`;
  card.style.left = `${Math.max(12, Math.min(innerWidth - card.offsetWidth - 12, left))}px`;
}

function step(walk) {
  const stop = walk.stops[walk.at];
  if (!stop) return leave();
  write(sessionStorage, walkKey, JSON.stringify(walk));
  if (location.pathname !== stop.path) return location.assign(stop.path);
  const holder = document.createElement("div");
  holder.innerHTML = stop.html;
  target = stop.target.split("|").map((selector) => document.querySelector(selector)).find((element) => element?.getClientRects().length) ?? document.querySelector("h1");
  ring?.remove();
  ring = Object.assign(document.createElement("div"), { className: "guide-ring" });
  document.body.append(ring);
  show(holder.firstElementChild);
  const box = target.getBoundingClientRect();
  if (target.closest(".site-header")) scrollTo({ top: 0, behavior: "instant" });
  else if (box.top < 60 || box.bottom > innerHeight - 220) scrollBy({ top: box.top - Math.max(100, Math.min(innerHeight * 0.55, innerHeight - box.height - 280)), behavior: "instant" });
  place();
  card.querySelector(".guide__go").focus({ preventScroll: true });
}

if (template) {
  const elements = () => [...template.content.cloneNode(true).querySelectorAll("[data-path]")];
  const start = () => step({ at: 0, stops: elements().map((element) => ({ path: element.dataset.path, target: element.dataset.target, html: element.outerHTML })) });
  const walking = () => { const walk = read(sessionStorage, walkKey); return walk && walk !== "done" ? JSON.parse(walk) : null; };
  document.addEventListener("click", (event) => {
    const does = event.target.closest?.("[data-guide]")?.dataset.guide;
    if (does === "start") start();
    else if (does === "next") { const walk = walking(); walk ? step({ ...walk, at: walk.at + 1 }) : leave(); }
    else if (does) leave();
  });
  addEventListener("keydown", (event) => { if (event.key === "Escape" && card) leave(); });
  addEventListener("scroll", place, { passive: true });
  addEventListener("resize", place);
  addEventListener("transitionend", place); // The bar slides back in.
  for (const button of document.querySelectorAll("[data-guide-again]")) button.hidden = false;

  const walk = walking();
  const asked = read(localStorage, offerKey);
  if (walk && location.pathname === walk.stops[walk.at]?.path) step(walk);
  else if (walk) write(sessionStorage, walkKey, null); // The visitor went their own way.
  else if (asked !== "done" && Number(asked) < Number(template.dataset.offers)) {
    setTimeout(function offer() {
      if (card) return;
      // On a phone both questions stand at the foot of the window: first the cookies, then this one.
      if (innerWidth < 1024 && document.querySelector(".consent-banner:not([hidden])")) { setTimeout(offer, 900); return; }
      write(localStorage, offerKey, Number(asked) + 1);
      show(template.content.cloneNode(true).querySelector(".guide--offer"));
    }, location.pathname === "/" && !matchMedia("(prefers-reduced-motion: reduce)").matches ? 3200 : 900);
  }
}
