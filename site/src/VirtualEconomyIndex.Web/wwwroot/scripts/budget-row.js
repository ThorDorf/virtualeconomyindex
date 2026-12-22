/* size-budget-bytes: 1024 */
// The slider moves the row to a price, swiping the row moves the slider, and the heading names the price in the middle.
for (const section of document.querySelectorAll('[data-enhance="budget-row"]')) {
  const row = section.querySelector("ul");
  const slider = section.querySelector("input");
  const heading = section.querySelector("h2");
  const items = [...row.children];

  const show = (index) => {
    items.forEach((item, position) => item.toggleAttribute("data-current", position === index));
    const price = items[index].querySelector(".budget-row__price").textContent;
    heading.textContent = section.dataset.heading.replace("{0}", price);
    slider.value = index;
    slider.setAttribute("aria-valuetext", price);
  };
  const centre = (index) => {
    row.scrollLeft = items[index].offsetLeft + items[index].offsetWidth / 2 - row.clientWidth / 2;
  };

  slider.addEventListener("input", () => centre(Number(slider.value)));
  row.addEventListener("scroll", () => {
    const middle = row.scrollLeft + row.clientWidth / 2;
    show(Math.min(items.length - 1, Math.max(0, Math.floor((middle - items[0].offsetLeft) / items[0].offsetWidth))));
  }, { passive: true });

  slider.hidden = false;
  section.dataset.ready = "";
  const start = Math.max(0, items.findIndex((item) => item.dataset.start === "true"));
  centre(start);
  show(start);
}
