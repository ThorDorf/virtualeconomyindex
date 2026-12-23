/* size-budget-bytes: 2048 */
// Dragging from a level to 99 scales the cost, the number of items and the bar of every training method. A method above the
// level of the reader counts from its own level.
const compact = new Intl.NumberFormat("en-US", { notation: "compact", minimumFractionDigits: 1, maximumFractionDigits: 1 });
const whole = new Intl.NumberFormat("en-US", { maximumFractionDigits: 0 });
const firstNumber = /[\d.,]*\d[KMB]?/;

const experienceOf = (level) => {
  let points = 0;
  for (let step = 1; step < level; step++) points += Math.floor(step + 300 * 2 ** (step / 7));
  return Math.floor(points / 4);
};

const scaler = (element, amount) => {
  const original = element.textContent;
  return (share) => {
    const scaled = Math.ceil(Math.abs(amount) * share);
    const replace = (text) => (/[KMB]/.test(text) && scaled >= 1e4 ? compact : whole).format(scaled);
    element.textContent = share < 1 ? original.replace(firstNumber, replace) : original;
  };
};

for (const section of document.querySelectorAll('[data-enhance="level-bar"]')) {
  const bar = section.querySelector(".level-bar");
  const input = bar.querySelector("input");
  const output = bar.querySelector("output");
  const remaining = bar.querySelector("p");
  const all = Number(section.dataset.experience);
  const shareFrom = (level) => (all - experienceOf(level)) / all;

  const methods = [...section.querySelectorAll("[data-cost]")].map((item) => {
    const rect = item.querySelector("rect");
    const length = Number(rect?.getAttribute("width"));
    const cost = item.querySelector(".method-bars__cost");
    const texts = [scaler(cost, item.dataset.cost), scaler(item.querySelector(".method-bars__note"), item.dataset.units)];
    return { item, rect, length, cost, texts, required: Number(item.dataset.level) || 1 };
  });

  const show = () => {
    const level = Number(input.value);
    const best = methods.find(({ required }) => required <= level);
    for (const { item, rect, length, texts, required } of methods) {
      const share = shareFrom(Math.max(level, required));
      rect?.setAttribute("width", length * share);
      for (const scale of texts) scale(share);
      item.toggleAttribute("data-locked", required > level);
      item.querySelector(".method-bars__best").hidden = item !== best?.item;
    }

    const share = shareFrom(level);
    output.textContent = level;
    remaining.textContent = remaining.dataset.text.replace("{0}", whole.format(all * share)).replace("{1}", `${whole.format((1 - share) * 100)}%`);
    input.style.setProperty("--level-share", (level - input.min) / (input.max - input.min));
    input.setAttribute("aria-valuetext", [level, remaining.textContent, best && `${best.item.querySelector(".method-bars__name").textContent}: ${best.cost.textContent}`].filter(Boolean).join(". "));
  };
  input.addEventListener("input", show);
  bar.hidden = false;
  show();
}
