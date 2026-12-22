/* size-budget-bytes: 1536 */
// A tile of the market map opens the item beside the map: the opening of its own page, with its graph and its best offer.
// The previous and the next tile are one press away. A click with a modifier key and a failed request go to the page itself.
for (const map of document.querySelectorAll('[data-enhance="item-panel"]')) {
  const panel = map.querySelector("dialog");
  const content = panel.querySelector("[data-panel-content]");
  const page = panel.querySelector("[data-panel-page]");
  const answers = new Map();
  let tiles = [];
  let current = 0;

  const read = (address) => {
    if (!answers.has(address)) {
      answers.set(address, fetch(address).then(async (response) => {
        const stage = response.ok && new DOMParser().parseFromString(await response.text(), "text/html").querySelector("[data-stage]");
        if (!stage) throw new Error(address);
        stage.querySelector("nav")?.remove();
        return stage;
      }));
    }
    return answers.get(address);
  };

  const show = async (index) => {
    current = (index + tiles.length) % tiles.length;
    const tile = tiles[current];
    page.href = tile.href;
    panel.setAttribute("aria-label", tile.querySelector(".market-map__name").textContent);
    content.setAttribute("aria-busy", "true");
    if (!panel.open) panel.showModal();
    try {
      const stage = await read(tile.href);
      if (tile !== tiles[current]) return;
      content.replaceChildren(stage.cloneNode(true));
      content.removeAttribute("aria-busy");
      content.scrollTop = 0;
      content.dispatchEvent(new Event("stage-added", { bubbles: true }));
      read(tiles[(current + 1) % tiles.length].href).catch(() => {});
    } catch {
      if (tile === tiles[current] && panel.open) location.href = tile.href;
    }
  };

  map.addEventListener("click", (event) => {
    const tile = event.target.closest(".market-map__tile");
    if (!tile || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    event.preventDefault();
    // A phone leaves the small tiles out, so the panel does too.
    tiles = [...map.querySelectorAll(".market-map__tile")].filter((candidate) => candidate.offsetParent);
    content.replaceChildren();
    show(tiles.indexOf(tile));
  });
  panel.addEventListener("click", (event) => {
    const step = event.target.closest("[data-panel-step]");
    if (step) show(current + Number(step.dataset.panelStep));
    if (event.target === panel || event.target.closest("[data-panel-close]")) panel.close();
  });
  panel.addEventListener("keydown", (event) => {
    const step = { ArrowLeft: -1, ArrowRight: 1 }[event.key];
    if (step) show(current + step);
  });
  panel.addEventListener("close", () => tiles[current].focus());
}
