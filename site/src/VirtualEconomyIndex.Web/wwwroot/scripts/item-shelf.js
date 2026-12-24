/* size-budget-bytes: 2048 */
// The item page: a swipe moves to the next cheaper or dearer item. The name and the price change at once; when the row rests on
// another item, the page of that item opens like after a tap on it. Without this script the neighbours are plain links.
const enhance = (shelf) => {
  const front = shelf.closest(".item-front");
  const places = [...shelf.children];
  const own = places.findIndex((place) => place.dataset.place === "current");
  const name = front.querySelector(".item-front__name");
  const kind = front.querySelector("[data-shelf-kind]");
  const price = front.querySelector(".price-display__value");
  const cells = front.querySelector(".item-front__cells");
  const chosen = cells?.querySelector("[aria-current]");
  if (chosen) cells.scrollLeft = chosen.offsetLeft - (cells.clientWidth - chosen.offsetWidth) / 2;
  if (places.length < 2 || !name) return;

  const texts = [name.textContent, kind?.textContent, price?.innerHTML];
  let shown = own;
  let resting;

  const wide = () => places[0].offsetWidth;
  const size = () => {
    const at = shelf.scrollLeft / wide();
    places.forEach((place, index) => place.style.setProperty("--near", Math.max(0, 1 - Math.abs(index - at))));
    return Math.max(0, Math.min(places.length - 1, Math.round(at)));
  };

  const show = (index) => {
    shown = index;
    const { name: itsName, kind: itsKind, price: itsPrice } = places[index].dataset;
    name.textContent = index === own ? texts[0] : itsName;
    if (kind) kind.textContent = index === own ? texts[1] : itsKind;
    if (price) price.innerHTML = index === own ? texts[2] : "";
    if (price && index !== own) price.textContent = itsPrice;
    front.toggleAttribute("data-leaving", index !== own);
  };

  const rest = () => {
    clearTimeout(resting);
    shelf.style.scrollBehavior = "auto";
    shelf.scrollLeft = own * wide();
    size();
    if (shown !== own) show(own);
  };

  shelf.toggleAttribute("data-live", true);
  rest();

  shelf.addEventListener("scroll", () => {
    const index = size();
    if (index !== shown) show(index);
    clearTimeout(resting);
    if (index !== own) resting = setTimeout(() => places[index].click(), 220);
  }, { passive: true });

  // The pages on both sides are fetched while the finger is down.
  shelf.addEventListener("pointerdown", () => {
    for (const place of [places[own - 1], places[own + 1]]) {
      if (place) document.head.append(Object.assign(document.createElement("link"), { rel: "prefetch", href: place.href }));
    }
  }, { once: true, passive: true });

  addEventListener("resize", rest);
  addEventListener("pageshow", (event) => event.persisted && rest());

  // Once in a visit the row moves a little, so that it is seen to move.
  try {
    if (!sessionStorage.itemShelf && !shelf.closest("dialog")) shelf.toggleAttribute("data-nudge", true);
    sessionStorage.itemShelf = 1;
  } catch { /* no storage: no nudge */ }
};

const enhanceIn = (root) => root.querySelectorAll('[data-enhance="item-shelf"]').forEach(enhance);
enhanceIn(document);
document.addEventListener("stage-added", (event) => enhanceIn(event.target));
