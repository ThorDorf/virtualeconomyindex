/* size-budget-bytes: 3072 */
// A choice swaps the list in place, so nothing else on the page moves; the price ranges become a slider with two ends.
const region = document.querySelector('[data-enhance="item-list-filter"]');
const parts = () => region.querySelectorAll("[data-list-part]");
const swipers = () => [...region.querySelectorAll(".picture-navigation, .item-list-filter__chips, .choice-control")];
let latest = 0;

const load = async (address, isBack) => {
  // The other currencies are written into the page while it loads.
  if (/display-currency=(?!USD)/.test(document.cookie)) return location.assign(address);
  const request = ++latest;
  region.setAttribute("aria-busy", "true");
  try {
    const response = await fetch(address);
    if (!response.ok) throw new Error(address);
    const page = new DOMParser().parseFromString(await response.text(), "text/html");
    if (request !== latest) return;
    const focused = document.activeElement.closest?.("[data-list-part]") && document.activeElement;
    const [label, text] = [focused?.getAttribute("aria-label"), focused?.textContent];
    const places = swipers().map((swiper) => swiper.scrollLeft);
    for (const part of parts()) part.replaceChildren(...page.querySelector(`[data-list-part="${part.dataset.listPart}"]`).childNodes);
    enhancePrice();
    swipers().forEach((swiper, index) => (swiper.scrollLeft = places[index]));
    if (focused) [...region.querySelectorAll("a, input")].find((element) => (label ? element.getAttribute("aria-label") === label : element.textContent === text))?.focus({ preventScroll: true });
    document.title = page.title;
    if (!isBack) history.pushState(null, "", address);
    region.removeAttribute("aria-busy");
    region.dispatchEvent(new Event("stage-added", { bubbles: true }));
  } catch {
    if (request === latest) location.assign(address);
  }
};

const enhancePrice = () => {
  const price = region.querySelector(".item-list-price");
  if (!price) return;
  const slider = price.querySelector(".item-list-price__slider");
  const [from, to] = slider.querySelectorAll("input");
  const stops = [...slider.querySelectorAll("li")];
  const last = stops.length - 1;
  const { any, under, over, between, base } = price.dataset;

  const show = () => {
    const [low, high] = [Number(from.value), Number(to.value)];
    const texts = [low, high].map((index) => stops[index].textContent);
    const chosen = low === 0 ? (high === last ? any : under.replace("{0}", texts[1])) : high === last ? over.replace("{0}", texts[0]) : between.replace("{0}", texts[0]).replace("{1}", texts[1]);
    slider.querySelector(".item-list-price__chosen").textContent = chosen;
    slider.querySelectorAll("rect").forEach((bar, index) => bar.toggleAttribute("data-out", index < low || index >= high));
    [from, to].forEach((end, index) => end.setAttribute("aria-valuetext", texts[index]));
  };

  for (const end of [from, to]) {
    end.addEventListener("input", () => {
      // The ends stay a step apart.
      if (end === from) from.value = Math.min(from.value, to.value - 1);
      else to.value = Math.max(to.value, Number(from.value) + 1);
      show();
    });
    end.addEventListener("change", () => {
      const address = new URL(base, location.href);
      if (from.value > 0) address.searchParams.set("price-from", stops[from.value].dataset.value);
      if (to.value < last) address.searchParams.set("price-to", stops[to.value].dataset.value);
      load(address.href);
    });
  }
  price.querySelector(".choice-control").hidden = true;
  slider.hidden = false;
  show();
};

region.addEventListener("click", (event) => {
  const link = event.target.closest('[data-list-part] a[rel="nofollow"], [data-list-part] .pagination a');
  if (!link?.href || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey || new URL(link.href).pathname !== location.pathname) return;
  event.preventDefault();
  load(link.href);
  if (link.closest(".pagination")) region.scrollIntoView();
});
addEventListener("popstate", () => load(location.href, true));
enhancePrice();
