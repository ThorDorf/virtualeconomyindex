/* size-budget-bytes: 3072 */
// The visitor picks two hubs; the better direction between them is lit and its result is written out.
for (const map of document.querySelectorAll('[data-enhance="route-map"]')) {
  const { tax, currency, digits: fractionDigits, jumps, textGain, textLoss, textNone, textTrip } = map.dataset;
  const hubs = [...map.querySelectorAll(".route-map__hub")];
  const route = map.querySelector(".route-map__route");
  const profit = map.querySelector(".route-map__profit");
  const lengths = JSON.parse(jumps);
  let chosen = [];

  const digits = (value, fraction) => value.toLocaleString("en-US", { minimumFractionDigits: fraction, maximumFractionDigits: fraction });
  const money = (value) => {
    const size = Math.abs(value);
    const text = size >= 1e9 ? digits(size / 1e9, 2) + "B" : size >= 1e6 ? digits(size / 1e6, 1) + "M" : digits(size, size >= 1e4 ? 0 : Number(fractionDigits));
    return (value < 0 ? "−" : "") + text + currency;
  };
  const trip = (from, to) => ({
    from, to, ask: Number(from.dataset.ask), bid: Number(to.dataset.bid),
    left: to.dataset.bid ? to.dataset.bid * (1 - tax / 100) - from.dataset.ask : -Infinity,
  });

  const show = () => {
    for (const hub of hubs) {
      hub.dataset.lit = chosen.includes(hub);
      hub.setAttribute("aria-pressed", chosen.includes(hub));
    }
    map.toggleAttribute("data-choosing", chosen.length === 1);
    if (chosen.length < 2) return;
    const best = [trip(chosen[0], chosen[1]), trip(chosen[1], chosen[0])].sort((first, second) => second.left - first.left)[0];
    const found = best.left > -Infinity;
    const [start, end] = [best.from, best.to].map((hub) => hub.querySelector(".route-map__star"));
    route.setAttribute("x1", start.getAttribute("cx"));
    route.setAttribute("y1", start.getAttribute("cy"));
    route.setAttribute("x2", end.getAttribute("cx"));
    route.setAttribute("y2", end.getAttribute("cy"));
    map.querySelector("h2").textContent = !found ? textNone : best.left > 0 ? textGain : textLoss;
    profit.hidden = !found;
    profit.firstElementChild.textContent = money(best.left);
    const names = [best.from.dataset.name, best.to.dataset.name];
    const values = [names[0], money(best.ask), names[1], money(best.bid), lengths[[...names].sort().join("|")]];
    map.querySelector(".route-map__lead").textContent = found ? textTrip.replace(/\{(\d)\}/g, (_, place) => values[place]) : "";
  };

  for (const hub of hubs) {
    const pick = () => {
      chosen = chosen.length === 2 ? [hub] : chosen.includes(hub) ? [] : [...chosen, hub];
      show();
    };
    hub.setAttribute("role", "button");
    hub.setAttribute("tabindex", "0");
    hub.setAttribute("aria-pressed", hub.dataset.lit);
    hub.addEventListener("click", pick);
    hub.addEventListener("keydown", (event) => {
      if (event.key !== "Enter" && event.key !== " ") return;
      event.preventDefault();
      pick();
    });
  }
  map.querySelector(".route-map__hint").hidden = false;
}
