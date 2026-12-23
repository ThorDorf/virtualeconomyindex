/* size-budget-bytes: 2304 */
// When the page opens, the line draws itself and the price runs through its days to today; touching the page ends it at once.
// Moving over the graph shows the price of that day in place of the current price; leaving it brings the current price back.
const enhance = (graph) => {
  const stage = graph.closest("[data-stage]");
  const price = stage?.querySelector(".price-display__value");
  const note = stage?.querySelector("[data-stage-note]");
  const dot = graph.querySelector("circle");
  const rule = graph.querySelector(".stage-graph__rule");
  if (!price || !note || !dot || !rule) return;

  const values = graph.dataset.values.split(" ").map(Number);
  const firstDay = Date.parse(graph.dataset.firstDay);
  const points = graph.querySelector("polyline").getAttribute("points").split(" ").map((pair) => Number(pair.split(",")[1]));
  const height = graph.querySelector("svg").viewBox.baseVal.height;
  const right = parseFloat(dot.getAttribute("cx"));
  // The price may be counting on from another wear: the number it ends at is the current one.
  const current = [price.dataset.countText ?? price.innerHTML, note.textContent];

  // Copper is counted in gold, silver and copper: 20999 is "2g 9s 99c", and from a hundred gold on only the gold is shown.
  const coin = (count, metal) => `${count}<span class="coin coin--${metal}">${metal[0]}</span>`;
  const coins = (copper) =>
    copper >= 1e6
      ? coin(Math.round(copper / 1e4).toLocaleString("en-US"), "gold")
      : [[copper / 1e4, "gold"], [(copper / 100) % 100, "silver"], [copper % 100, "copper"]].filter(([count]) => count >= 1).map(([count, metal]) => coin(Math.floor(count), metal)).join(" ") || coin(0, "copper");

  const textOf = (value) => {
    if (graph.dataset.copper === "True") return coins(Math.round(value));
    const digits = value < 10000 ? Number(graph.dataset.decimals) : 0;
    // A price below one cent keeps four significant digits, as everywhere on the site.
    const format = digits && value > 0 && value < 0.01 ? { maximumSignificantDigits: 4 } : { minimumFractionDigits: digits, maximumFractionDigits: digits };
    return graph.dataset.prefix + value.toLocaleString("en-US", format) + graph.dataset.suffix;
  };

  const show = (index, priceText, noteText) => {
    const left = (right * index) / (values.length - 1) + "%";
    const top = (points[index] / height) * 100 + "%";
    dot.setAttribute("cx", left);
    dot.setAttribute("cy", top);
    rule.setAttribute("x1", left);
    rule.setAttribute("x2", left);
    rule.setAttribute("y1", top);
    price.innerHTML = priceText;
    note.textContent = noteText;
  };

  // The whole ground answers, not only the thin line; the text and the buttons on it do not.
  const ground = graph.parentElement;
  ground.addEventListener("pointermove", (event) => {
    const box = graph.getBoundingClientRect();
    const share = ((event.clientX - box.left) / box.width) * (100 / right);
    const index = Math.max(0, Math.min(values.length - 1, Math.round(share * (values.length - 1))));
    arrive.end?.();
    stage.toggleAttribute("data-reading", true);
    show(
      index,
      textOf(values[index]),
      new Date(firstDay + index * 864e5).toLocaleDateString("en-GB", { day: "numeric", month: "long", timeZone: "UTC" }),
    );
  });

  ground.addEventListener("pointerleave", () => {
    stage.toggleAttribute("data-reading", false);
    show(values.length - 1, ...current);
  });

  arrive(stage, graph.querySelector(".stage-graph__plot"), values.length - 1, (index) => show(index, textOf(values[index]), current[1]), () => show(values.length - 1, ...current));
};

// Only for the opening of a page, and not again when the visitor changes the wear or the range of the same page.
const arrive = (stage, plot, last, showDay, finish) => {
  const isSamePage = "counted" in stage.dataset || document.referrer.split("?")[0] === location.href.split("?")[0];
  if (!stage.querySelector("h1") || stage.closest("dialog") || last < 6 || isSamePage || document.hidden || matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  let start;
  let isOver = false;
  arrive.end = () => {
    if (isOver) return;
    isOver = true;
    plot.style.clipPath = "";
    stage.removeAttribute("data-arriving");
    finish();
  };
  const step = (now) => {
    if (isOver) return;
    start ??= now;
    const time = (now - start) / 900;
    if (time >= 1) return arrive.end();
    const share = 1 - (1 - time) ** 3;
    plot.style.clipPath = `inset(-1rem ${100 - share * 100}% -1rem 0)`;
    showDay(Math.round(share * last));
    requestAnimationFrame(step);
  };
  stage.toggleAttribute("data-arriving", true);
  requestAnimationFrame(step);
  addEventListener("pagehide", arrive.end, { once: true });
};

const enhanceIn = (root) => root.querySelectorAll('[data-enhance="stage-graph"]').forEach(enhance);
enhanceIn(document);
// The calculator replaces its answer, and the item panel its stage, without loading the page again.
["calculator-answer", "stage-added"].forEach((name) => document.addEventListener(name, (event) => enhanceIn(event.target)));
