/* size-budget-bytes: 4096 */
// The page with every chart of an item. The charts stand there without it; it says what is under the pointer, changes a chart without loading
// the page again, and closes the page with Escape.
const root = document.querySelector('[data-enhance="analytics"]');
const day = (first, index) => new Date(Date.parse(first) + index * 864e5).toLocaleDateString("en-GB", { day: "numeric", month: "long", year: "numeric", timeZone: "UTC" });
const signed = (percent) => (percent > 0 ? "+" : percent < 0 ? "−" : "") + Math.abs(percent).toFixed(Math.abs(percent) < 9.95 ? 1 : 0) + "%";

const money = (value, { prefix, suffix, decimals, copper }) => {
  if (copper !== undefined) {
    const parts = value >= 1e6 ? [[value / 1e4, "g"]] : [[value / 1e4, "g"], [(value / 100) % 100, "s"], [value % 100, "c"]];
    return parts.map(([count, metal]) => [Math.floor(count), metal]).filter(([count]) => count).map(([count, metal]) => count.toLocaleString("en-US") + metal).join(" ") || "0c";
  }
  const digits = value < 10000 ? Number(decimals) : 0;
  const format = digits && value > 0 && value < 0.01 ? { maximumSignificantDigits: 4 } : { minimumFractionDigits: digits, maximumFractionDigits: digits };
  return prefix + value.toLocaleString("en-US", format) + suffix;
};

const enhance = (panel) => {
  const plot = panel.querySelector("[data-plot]");
  const caption = panel.querySelector("[data-caption]");
  if (!plot || !caption) return;
  const usual = caption.innerHTML;
  let lit;
  let ending;
  const end = () => {
    lit?.removeAttribute("data-reading");
    lit = undefined;
    plot.querySelector("[data-plot-reading]")?.replaceChildren();
    caption.innerHTML = usual;
  };

  const lines = [...plot.querySelectorAll("data")].map((line) => line.value.split(" ").map(Number));
  const readLines = (event) => {
    const { low, high, firstDay, percent } = plot.dataset;
    const box = plot.getBoundingClientRect();
    const last = lines[0].length - 1;
    const index = Math.max(0, Math.min(last, Math.round(((event.clientX - box.left) / box.width) * last)));
    const left = (100 * index) / last;
    const top = (value) => ((high - value) / (high - low)) * 100;
    plot.querySelector("[data-plot-reading]").innerHTML =
      `<line class="plot__rule" x1="${left}%" x2="${left}%" y1="0" y2="100%"/>` +
      lines.map((line, place) => `<circle class="plot__point${place ? " plot__point--other" : ""}" cx="${left}%" cy="${top(line[index])}%" r="5"/>`).join("");
    const names = [...new DOMParser().parseFromString(usual, "text/html").querySelectorAll(".analytics__line")].map((name) => name.textContent.replace(/ [+−]?[\d.,]+%$/, ""));
    const own = lines[0];
    caption.textContent =
      day(firstDay, index) + ": " +
      (percent === undefined
        ? `${money(own[index], plot.dataset)}, ${signed((own[last] / own[index] - 1) * 100)} since then`
        : lines.length > 1 ? lines.map((line, place) => `${names[place]} ${signed(line[index])}`).join(", ") : signed(own[index]));
  };

  const read = (event) => {
    clearTimeout(ending);
    if (lines.length) return readLines(event);
    const under = document.elementFromPoint(event.clientX, event.clientY)?.closest("[data-say]");
    if (!under || !plot.contains(under)) return;
    lit?.removeAttribute("data-reading");
    lit = under;
    lit.toggleAttribute("data-reading", true);
    caption.textContent = lit.dataset.say;
  };

  plot.addEventListener("pointerdown", read);
  plot.addEventListener("pointermove", read);
  // A finger that lifts leaves the words standing for a moment.
  for (const name of ["pointerleave", "pointercancel"])
    plot.addEventListener(name, (event) => {
      clearTimeout(ending);
      if (event.pointerType === "mouse") end();
      else ending = setTimeout(end, 4000);
    });
};

root.querySelectorAll(".analytics__panel").forEach(enhance);

// Other days, candles or another item: only the chart changes, and the address with it.
let asked = 0;
root.addEventListener("click", async (event) => {
  const link = event.target.closest(".analytics__choices a, .analytics__partners a");
  if (!link || event.metaKey || event.ctrlKey || event.shiftKey) return;
  event.preventDefault();
  const own = ++asked;
  const panel = link.closest(".analytics__panel");
  const scrolled = panel.querySelector(".analytics__partners")?.scrollLeft;
  try {
    const response = await fetch(link.href.split("#")[0]);
    if (!response.ok) throw response;
    const next = new DOMParser().parseFromString(await response.text(), "text/html").getElementById(panel.id);
    if (own !== asked) return;
    // The chart keeps its place on the page, whatever it finds in the other days.
    for (const part of [".analytics__words", ".analytics__chart"]) panel.querySelector(part).replaceWith(next.querySelector(part));
    enhance(panel);
    const partners = panel.querySelector(".analytics__partners");
    if (partners) partners.scrollLeft = scrolled;
    history.replaceState(null, "", link.href);
  } catch {
    location.href = link.href;
  }
});

addEventListener("keydown", (event) => event.key === "Escape" && root.querySelector("[data-close]").click());
