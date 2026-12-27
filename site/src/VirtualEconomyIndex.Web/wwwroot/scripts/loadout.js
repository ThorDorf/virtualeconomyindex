/* size-budget-bytes: 5120 */
// Every loadout is loaded once, so that sliding over the colours or the budget answers at once. A swapped skin stays until the
// colour changes; the server then makes the loadout around it.
const money = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" });
const isStill = matchMedia("(prefers-reduced-motion: reduce)").matches;

const run = (root) => {
  const total = root.querySelector(".loadout__total");
  const colours = root.querySelector(".loadout__colours");
  const links = [...colours.children];
  const form = root.querySelector(".loadout__budget");
  const range = form.querySelector("input");
  const select = form.querySelector("select");
  const reading = form.querySelector("[data-budget]");
  const places = [...root.querySelectorAll(".loadout__skin")];
  const rows = [...root.querySelectorAll("[data-budget-position]")];
  const dialog = root.querySelector("dialog");
  const swap = dialog.querySelector("[data-swap]");
  const page = dialog.querySelector("a");
  let kept = new URLSearchParams(root.dataset.kept);
  let shown = Number(total.dataset.cents);
  let latest = 0;
  let frame, all, open;

  const linkOf = (colour) => links.find((link) => link.dataset.colour === colour);
  const loadoutOf = (colour, position) => all.loadouts[colour][position].map((number) => all.skins[number]);

  const picture = (stage, address, delay) => {
    if (stage.dataset.address === address) return;
    stage.dataset.address = address;
    const next = new Image();
    next.alt = "";
    next.src = address;
    next.decode().catch(() => {}).then(() => {
      if (stage.dataset.address !== address) return;
      const former = [...stage.children];
      stage.append(next);
      if (isStill) return former.forEach((image) => image.remove());
      next.animate([{ opacity: 0, transform: "translateY(26px) scale(.86)" }, { opacity: 1, transform: "none" }], { duration: 340, delay, easing: "cubic-bezier(.2,.9,.25,1.12)", fill: "backwards" });
      for (const image of former) image.animate([{ opacity: 1 }, { opacity: 0, transform: "translateY(-14px) scale(.94)" }], { duration: 150, delay, fill: "forwards" }).onfinish = () => image.remove();
    });
  };

  const count = (cents) => {
    cancelAnimationFrame(frame);
    const from = shown;
    const start = performance.now();
    const step = (now) => {
      const part = isStill ? 1 : Math.min(1, Math.max(0, (now - start) / 380));
      shown = part < 1 ? from + (cents - from) * (1 - (1 - part) ** 3) : cents;
      total.textContent = money.format(shown / 100);
      if (part < 1) frame = requestAnimationFrame(step);
    };
    frame = requestAnimationFrame(step);
  };

  const show = (skins) => {
    let order = 0;
    for (const place of places) {
      const skin = skins.find((candidate) => candidate.slot === place.dataset.slot);
      const stage = place.firstElementChild;
      place.hidden = !skin;
      place.skin = skin;
      if (!skin) {
        stage.replaceChildren();
        delete stage.dataset.address;
        continue;
      }
      place.href = skin.path;
      place.dataset.slug = skin.slug;
      picture(stage, skin.picture, 30 * order++);
      for (const part of ["weapon", "name", "exterior"]) place.querySelector(`[data-${part}]`).textContent = skin[part];
      place.querySelector(".loadout__price").textContent = skin.price;
    }
    count(skins.reduce((sum, skin) => sum + skin.cents, 0));
    if (dialog.open) enlarge();
  };

  const addressOf = (colour) => {
    const query = new URLSearchParams(kept);
    if (range.value !== range.defaultPosition) query.set("budget", select.options[range.value].value);
    return linkOf(colour).pathname + (query.size ? "?" + query : "");
  };
  const remember = () => history.replaceState(history.state, "", addressOf(root.dataset.colour));

  // One loadout around the kept skins; the newest question wins.
  const ask = async (extra) => {
    const ticket = ++latest;
    const query = new URLSearchParams({ ...Object.fromEntries(kept), ...extra, colour: root.dataset.colour, budget: select.options[range.value].value });
    const response = await fetch(root.dataset.one + "?" + query);
    if (ticket !== latest) return null;
    return response.ok ? response.json() : null;
  };

  const update = async () => {
    const budget = select.options[range.value].text;
    reading.textContent = budget;
    range.setAttribute("aria-valuetext", budget);
    range.style.setProperty("--filled", (range.value / range.max) * 100 + "%");
    select.selectedIndex = range.value;
    if (kept.size) {
      const skins = await ask({});
      if (skins) show(skins);
      return;
    }
    latest++;
    show(loadoutOf(root.dataset.colour, range.value));
  };

  const paint = (colour) => {
    if (colour === root.dataset.colour) return;
    const link = linkOf(colour);
    root.dataset.colour = colour;
    for (const other of links) other.toggleAttribute("aria-current", false);
    link.setAttribute("aria-current", "page");
    kept = new URLSearchParams();
    form.action = link.href;
    for (const name of root.querySelectorAll("[data-colour-name]")) name.textContent = link.textContent;
    document.title = link.dataset.title;
    for (const row of rows) {
      const query = new URL(row.href).search;
      row.href = link.pathname + query;
      row.querySelector(".loadout__row").replaceChildren(...loadoutOf(colour, row.dataset.budgetPosition).map((skin) => {
        const image = new Image();
        image.loading = "lazy";
        image.alt = `${skin.weapon} ${skin.name}`;
        image.src = skin.picture;
        return image;
      }));
    }
    update();
  };

  const enlarge = () => {
    const skin = places.find((place) => place.dataset.slot === open).skin;
    if (!skin) return dialog.close();
    picture(dialog.querySelector(".loadout__picture"), skin.picture, 0);
    dialog.querySelector("h2").textContent = skin.name;
    dialog.querySelector("[data-kind]").textContent = [skin.weapon, skin.exterior].filter((part) => part && part !== "Standard" && part !== skin.name).join(", ");
    dialog.querySelector(".loadout__large-price").textContent = skin.price;
    page.href = skin.path;
  };

  const begin = () => {
    range.defaultPosition = String([...select.options].findIndex((option) => option.value === root.dataset.usual));
    select.hidden = true;
    form.querySelector("button").hidden = true;
    range.hidden = reading.hidden = false;
    range.style.setProperty("--filled", (range.value / range.max) * 100 + "%");
    for (const place of places) {
      if (place.hidden) continue;
      place.firstElementChild.dataset.address = place.querySelector("img")?.src ?? "";
      place.skin = all.skins.find((skin) => skin.slug === place.dataset.slug && skin.price === place.querySelector(".loadout__price").textContent);
    }
    if (places.some((place) => !place.hidden && !place.skin)) update();

    let isDown = false;
    const colourAt = (x) => {
      const box = colours.getBoundingClientRect();
      return links[Math.max(0, Math.min(links.length - 1, Math.floor(((x - box.left) / box.width) * links.length)))].dataset.colour;
    };
    colours.addEventListener("pointerdown", (event) => {
      if (event.button) return;
      isDown = true;
      colours.setPointerCapture(event.pointerId);
      paint(colourAt(event.clientX));
    });
    colours.addEventListener("pointermove", (event) => isDown && paint(colourAt(event.clientX)));
    for (const name of ["pointerup", "pointercancel"]) colours.addEventListener(name, () => {
      if (isDown) remember();
      isDown = false;
    });
    colours.addEventListener("click", (event) => {
      if (event.ctrlKey || event.metaKey || event.shiftKey) return;
      event.preventDefault();
      const link = event.target.closest("a");
      if (event.detail || !link) return;
      paint(link.dataset.colour);
      remember();
    });
    range.addEventListener("input", update);
    range.addEventListener("change", remember);
    root.querySelector(".loadout__list").addEventListener("click", (event) => {
      const row = event.target.closest("[data-budget-position]");
      if (!row || event.ctrlKey || event.metaKey || event.shiftKey) return;
      event.preventDefault();
      kept = new URLSearchParams();
      range.value = row.dataset.budgetPosition;
      update();
      remember();
      root.scrollIntoView({ behavior: isStill ? "auto" : "smooth" });
    });
    for (const place of places) place.addEventListener("click", (event) => {
      if (event.ctrlKey || event.metaKey || event.shiftKey || !place.skin) return;
      event.preventDefault();
      open = place.dataset.slot;
      swap.hidden = false;
      enlarge();
      dialog.showModal();
    });
    swap.addEventListener("click", async () => {
      const current = places.find((place) => place.dataset.slot === open).skin;
      const skins = await ask({ [open]: current.slug, swap: open });
      const next = skins?.find((skin) => skin.slot === open);
      if (!next) {
        swap.hidden = true;
        return;
      }
      kept.set(open, next.slug);
      show(skins);
      remember();
    });
    dialog.querySelector(".loadout__close").addEventListener("click", () => dialog.close());
    dialog.addEventListener("click", (event) => event.target === dialog && dialog.close());
  };

  fetch(root.dataset.all).then((response) => response.json()).then((answer) => {
    all = answer;
    begin();
  });
};

for (const root of document.querySelectorAll('[data-enhance="loadout"]')) run(root);
