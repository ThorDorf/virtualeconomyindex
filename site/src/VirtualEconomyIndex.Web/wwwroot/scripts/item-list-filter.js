/* size-budget-bytes: 3584 */
// A choice swaps the list in place, so nothing else on the page moves; the price ranges become a slider with two ends.
const region = document.querySelector('[data-enhance="item-list-filter"]');
const swipers = () => [...region.querySelectorAll(".picture-navigation, .item-list-filter__chips, .item-list-filter__row--long, .choice-control")];
const pageOf = (address) => new URL(address, location.href).pathname + new URL(address, location.href).search;
let latest = 0;
let shown = location.href;
let wanted = location.href;
let isDragging = false;
let timer;

const load = async (address, { isBack = false, otherwise = address } = {}) => {
  // The other currencies are written into the page while it loads.
  if (/display-currency=(?!USD)/.test(document.cookie)) return location.assign(address);
  const request = ++latest;
  wanted = address;
  region.setAttribute("aria-busy", "true");
  try {
    const response = await fetch(address);
    if (!response.ok) throw new Error(address);
    const page = new DOMParser().parseFromString(await response.text(), "text/html");
    // The slider is not taken from under a finger.
    while (isDragging) await new Promise((resolve) => setTimeout(resolve, 50));
    if (request !== latest) return;
    const focused = region.contains(document.activeElement) && document.activeElement;
    const [label, text] = focused ? [focused.getAttribute("aria-label"), focused.textContent] : [];
    const places = swipers().map((swiper) => swiper.scrollLeft);
    for (const part of region.querySelectorAll("[data-list-part]")) part.replaceChildren(...page.querySelector(`[data-list-part="${part.dataset.listPart}"]`).childNodes);
    shown = address;
    enhancePrice();
    swipers().forEach((swiper, index) => (swiper.scrollLeft = places[index]));
    if (focused) {
      const same = [...region.querySelectorAll("a, input")].find((element) => (label ? element.getAttribute("aria-label") === label : element.textContent === text));
      (same ?? region.querySelector("[role=status]")).focus({ preventScroll: true });
    }
    document.title = page.title;
    if (!isBack) history.pushState(null, "", address);
    region.removeAttribute("aria-busy");
    region.dispatchEvent(new Event("stage-added", { bubbles: true }));
  } catch {
    if (request !== latest) return;
    if (otherwise === address) location.assign(address);
    else load(otherwise);
  }
};

// A second tap before the answer to the first keeps the first: what it changes is changed in the address already asked for.
const choose = (address) => {
  const target = new URL(address, location.href);
  const before = new URL(shown).searchParams;
  const both = new URL(wanted);
  if (both.pathname !== target.pathname) return load(target.href);
  for (const name of new Set([...before.keys(), ...target.searchParams.keys()])) {
    const value = target.searchParams.get(name);
    if (value === before.get(name)) continue;
    if (value === null) both.searchParams.delete(name);
    else both.searchParams.set(name, value);
  }
  both.hash = target.hash;
  load(both.href, { otherwise: target.href });
};

const enhancePrice = () => {
  const price = region.querySelector(".item-list-price");
  if (!price) return;
  const slider = price.querySelector(".item-list-price__slider");
  const [from, to] = slider.querySelectorAll("input");
  const bars = [...slider.querySelectorAll("rect")];
  const stops = [...slider.querySelectorAll("li")];
  const last = stops.length - 1;
  const { any, under, over, between, base } = price.dataset;

  const show = () => {
    const [low, high] = [Number(from.value), Number(to.value)];
    const texts = [low, high].map((index) => stops[index].textContent);
    const chosen = low === 0 ? (high === last ? any : under.replace("{0}", texts[1])) : high === last ? over.replace("{0}", texts[0]) : between.replace("{0}", texts[0]).replace("{1}", texts[1]);
    slider.querySelector(".item-list-price__chosen").textContent = chosen;
    bars.forEach((bar, index) => bar.toggleAttribute("data-out", index < low || index >= high));
    [from, to].forEach((end, index) => end.setAttribute("aria-valuetext", texts[index]));
    // Near the right edge the lower end lies on top, or nobody could take it back.
    from.classList.toggle("item-list-price__top", low > last / 2);
  };
  const isEmpty = () => !bars.slice(from.value, to.value).some((bar) => bar.dataset.count > 0);

  for (const end of [from, to]) {
    end.addEventListener("pointerdown", () => (isDragging = true));
    end.addEventListener("input", () => {
      // The ends enclose at least one item.
      if (end === from) {
        from.value = Math.min(from.value, to.value - 1);
        while (from.value > 0 && isEmpty()) from.value--;
      } else {
        to.value = Math.max(to.value, Number(from.value) + 1);
        while (to.value < last && isEmpty()) to.value++;
      }
      show();
    });
    end.addEventListener("change", () => {
      clearTimeout(timer);
      timer = setTimeout(() => {
        const address = new URL(base, location.href);
        if (from.value > 0) address.searchParams.set("price-from", stops[from.value].dataset.value);
        if (to.value < last) address.searchParams.set("price-to", stops[to.value].dataset.value);
        choose(address.href);
      }, 200);
    });
  }
  price.querySelector(".choice-control").hidden = true;
  slider.hidden = false;
  show();
};

for (const type of ["pointerup", "pointercancel"]) addEventListener(type, () => setTimeout(() => (isDragging = false), 250));
region.addEventListener("click", (event) => {
  const link = event.target.closest('[data-list-part] a[rel="nofollow"], [data-list-part] .pagination a');
  if (!link?.href || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey || new URL(link.href).pathname !== location.pathname) return;
  event.preventDefault();
  clearTimeout(timer);
  // Clearing and turning the page mean what they say, whatever was asked for before.
  if (link.closest('.pagination, [data-list-part="clear"]')) load(link.href);
  else choose(link.href);
  if (link.closest(".pagination")) region.scrollIntoView();
});
// A link to a place on the page fires this too.
addEventListener("popstate", () => pageOf(location.href) !== pageOf(shown) && load(location.href, { isBack: true }));
enhancePrice();
