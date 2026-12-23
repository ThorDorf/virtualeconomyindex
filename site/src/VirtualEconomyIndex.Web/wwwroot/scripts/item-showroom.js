/* size-budget-bytes: 1536 */
// Choosing an item brings it onto the stage: the ground changes colour, the line moves to the new line and the number counts to
// the new price. Choosing it once more, or with a modifier key, goes to its page.
const duration = 700;
const still = matchMedia("(prefers-reduced-motion: reduce)");
const sizes = { K: 1e3, M: 1e6, B: 1e9 };
const sizeOf = (text) => sizes[text.at(-1)] ?? 1;
const amountOf = (text) => parseFloat(text.replaceAll(",", "")) * sizeOf(text);
const parse = (points) => points.split(" ").map((pair) => pair.split(",").map(Number));

for (const room of document.querySelectorAll('[data-enhance="item-showroom"]')) {
  const stage = room.querySelector("[data-stage]");
  const links = [...room.querySelectorAll(".picture-navigation__link")];
  const templates = room.querySelectorAll("template");
  let frame;

  const mark = (chosen) => links.forEach((link) => (link === chosen ? link.setAttribute("aria-current", "true") : link.removeAttribute("aria-current")));
  const read = () => ({
    price: stage.querySelector(".price-display__value"),
    line: stage.querySelector(".stage-graph__line"),
    ground: stage.querySelector(".stage-graph__ground"),
  });

  const show = (index) => {
    cancelAnimationFrame(frame);
    const before = read();
    const from = parse(before.line.getAttribute("points"));
    const fromPrice = amountOf(before.price.textContent);
    const next = templates[index].content.firstElementChild.cloneNode(true);
    stage.dataset.itemTint = next.dataset.itemTint;
    stage.replaceChildren(...next.childNodes);
    stage.dispatchEvent(new Event("stage-added", { bubbles: true }));
    if (still.matches) return;

    const { price, line, ground } = read();
    const [text, linePoints, groundPoints] = [price.textContent, line.getAttribute("points"), ground.getAttribute("points")];
    const to = parse(linePoints);
    const toPrice = amountOf(text);
    const corners = groundPoints.slice(linePoints.length);
    const digits = text.split(".")[1] ? 1 : 0;
    const letter = sizeOf(text) > 1 ? text.at(-1) : "";
    let start;
    stage.removeAttribute("data-arriving");
    void stage.offsetWidth;
    stage.setAttribute("data-arriving", "");
    const step = (now) => {
      start ??= now;
      const time = Math.min((now - start) / duration, 1);
      const share = 1 - (1 - time) ** 3;
      const points = to.map(([x, y], position) => {
        const old = from[Math.round((position * (from.length - 1)) / (to.length - 1))][1];
        return x + "," + (old + (y - old) * share).toFixed(1);
      }).join(" ");
      line.setAttribute("points", time < 1 ? points : linePoints);
      ground.setAttribute("points", time < 1 ? points + corners : groundPoints);
      // Whoever reads a day of the line meanwhile sees that day.
      if (!stage.hasAttribute("data-reading")) price.textContent = time < 1 ? ((fromPrice + (toPrice - fromPrice) * share) / sizeOf(text)).toLocaleString("en-US", { minimumFractionDigits: digits, maximumFractionDigits: digits }) + letter : text;
      if (time < 1) frame = requestAnimationFrame(step);
    };
    step(performance.now());
  };

  mark(links[0]);
  links.forEach((link, index) => link.addEventListener("click", (event) => {
    if (link.hasAttribute("aria-current") || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    event.preventDefault();
    mark(link);
    show(index);
  }));
}
