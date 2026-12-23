/* size-budget-bytes: 3072 */
// Coins or bonds, and the period, change the line, the large number and the numbers of the periods without loading the page.
// Moving over the line shows the price of that week. The numbers are printed as PriceHistoryFormat does.
const width = 1000;
const height = 300;
const margin = 12;
const dayMilliseconds = 864e5;
const still = matchMedia("(prefers-reduced-motion: reduce)").matches;
const digits = (value, count) => value.toLocaleString("en-US", { minimumFractionDigits: count, maximumFractionDigits: count });

const change = (factor) => {
  if (factor >= 10) return "×" + digits(factor, 0);
  const percent = (factor - 1) * 100;
  const size = digits(Math.abs(percent), Math.abs(percent) >= 10 ? 0 : 1);
  return size === "0.0" ? "0%" : (percent < 0 ? "−" : "+") + size + "%";
};
const coins = (amount) => (amount >= 1e9 ? digits(amount / 1e9, 2) + "B" : amount >= 1e6 ? digits(amount / 1e6, amount >= 1e8 ? 0 : 1) + "M" : digits(amount, 0));

for (const page of document.querySelectorAll('[data-enhance="price-history"]')) {
  const data = page.dataset;
  const find = (selector) => page.querySelector(selector);
  const series = { coins: data.coins.split(" ").map(Number), bonds: data.bonds?.split(" ").map(Number) };
  const start = Number(data.firstWeek);
  const units = [...page.querySelectorAll("[data-unit]")];
  const periods = [...page.querySelectorAll("[data-first]")];
  const marks = [...page.querySelectorAll("[data-week]")];
  const graph = find("[data-graph]");
  const [line, ground, dot] = ["polyline", "polygon", "circle"].map(find);
  const isCurrent = (link) => link.hasAttribute("aria-current");
  let unit = units.find(isCurrent)?.dataset.unit ?? "coins";
  let first = Number(periods.find(isCurrent).dataset.first);
  let shape = null;
  let number = 1;
  let frame;

  const shown = () => series[unit].slice(first - start);
  const month = (week, day) => new Date((week * 7 + 5) * dayMilliseconds).toLocaleDateString("en-GB", { day, month: "long", year: "numeric", timeZone: "UTC" });
  const price = (value) => {
    if (data.hasPrice === "false") return "";
    if (unit === "coins") return data.textCoins.replace("{0}", coins(value));
    return value < 0.1 ? data.textPerBond.replace("{0}", digits(1 / value, 0)) : data.textBonds.replace("{0}", digits(value, value >= 100 ? 0 : value >= 1 ? 1 : 2));
  };
  const heights = (values) => {
    const low = Math.min(...values);
    const high = Math.max(...values);
    return values.map((value) => (high === low ? height / 2 : margin + ((high - value) / (high - low)) * (height - 2 * margin)));
  };
  const draw = (tops) => {
    const points = tops.map((top, index) => `${((width * index) / (tops.length - 1)).toFixed(1)},${top.toFixed(1)}`).join(" ");
    line.setAttribute("points", points);
    ground.setAttribute("points", `${points} ${width},${height} 0,${height}`);
    dot.setAttribute("cx", "100%");
    dot.setAttribute("cy", (tops.at(-1) / height) * 100 + "%");
  };
  const say = (factor, value, note) => {
    find("[data-change]").textContent = change(factor);
    find("[data-price]").textContent = price(value);
    find("[data-since]").textContent = note;
  };
  const since = () => `since ${month(first, shown().length <= 61 ? "numeric" : undefined)}`;
  const rest = () => say(shown().at(-1) / shown()[0], shown().at(-1), since());

  const show = () => {
    cancelAnimationFrame(frame);
    const values = shown();
    const target = heights(values);
    const factor = values.at(-1) / values[0];
    // The old line, stretched to the number of weeks of the new one, moves into the new one.
    const from = shape ? target.map((_, index) => shape[Math.round((index * (shape.length - 1)) / (target.length - 1))]) : target.map(() => height - margin);
    const numberFrom = number;
    let begin;
    const step = (now) => {
      begin ??= now;
      const time = still ? 1 : Math.min((now - begin) / 600, 1);
      const share = 1 - (1 - time) ** 3;
      shape = target.map((top, index) => from[index] + (top - from[index]) * share);
      number = numberFrom + (factor - numberFrom) * share;
      draw(shape);
      say(number, values.at(-1), since());
      if (time < 1) frame = requestAnimationFrame(step);
    };
    frame = requestAnimationFrame(step);
    const last = start + series[unit].length - 1;
    for (const mark of marks) {
      const left = ((mark.dataset.week - first) / (last - first)) * 100;
      mark.toggleAttribute("hidden", left <= 0);
      mark.style.display = left <= 0 ? "none" : "";
      mark.setAttribute("x1", left + "%");
      mark.setAttribute("x2", left + "%");
    }
    for (const period of periods) period.querySelector("strong").textContent = change(series[unit].at(-1) / series[unit][period.dataset.first - start]);
  };

  const choose = (links, link) => {
    for (const other of links) other.toggleAttribute("aria-current", false);
    link.setAttribute("aria-current", "true");
    // Each link keeps what the other row has chosen, also when it is opened in a new tab.
    for (const other of [...units, ...periods]) {
      const address = new URL(other.href);
      const chosen = new URL(link.href).searchParams;
      const name = links === units ? "in" : "period";
      if (!links.includes(other)) {
        chosen.has(name) ? address.searchParams.set(name, chosen.get(name)) : address.searchParams.delete(name);
        other.href = address;
      }
    }
    history.replaceState(null, "", link.href);
    show();
  };
  page.addEventListener("click", (event) => {
    const link = event.target.closest("[data-unit], [data-first]");
    if (!link || event.ctrlKey || event.metaKey || event.shiftKey) return;
    event.preventDefault();
    if (link.dataset.unit) {
      unit = link.dataset.unit;
      choose(units, link);
    } else {
      first = Number(link.dataset.first);
      choose(periods, link);
    }
  });

  graph.addEventListener("pointermove", (event) => {
    const box = graph.getBoundingClientRect();
    const values = shown();
    const index = Math.max(0, Math.min(values.length - 1, Math.round(((event.clientX - box.left) / box.width) * (values.length - 1))));
    if (!shape || shape.length !== values.length) return;
    dot.setAttribute("cx", (index / (values.length - 1)) * 100 + "%");
    dot.setAttribute("cy", (shape[index] / height) * 100 + "%");
    // Beside a mark the name of the update stands in place of the day.
    const near = marks.find((mark) => Math.abs(mark.dataset.week - first - index) <= Math.max(1, values.length / 150));
    say(values[index] / values[0], values[index], near?.dataset.name ?? month(first + index, "numeric"));
  });
  graph.addEventListener("pointerleave", () => {
    if (shape) {
      draw(shape);
      rest();
    }
  });
  show();
}
