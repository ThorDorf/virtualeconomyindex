/* size-budget-bytes: 1440 */
// Every slot leafs through its skins by its buttons or a swipe, "Surprise me" fills all of them, and the total counts along.
const still = matchMedia("(prefers-reduced-motion: reduce)");
for (const kit of document.querySelectorAll('[data-enhance="game-kit"]')) {
  const total = kit.querySelector(".game-kit__total");
  const label = kit.querySelector(".game-kit__label");
  const surprise = kit.querySelector(".game-kit__surprise");
  const spoken = kit.querySelector(".game-kit__spoken");
  const cheapest = label.textContent;
  const format = (sum) => "$" + sum.toLocaleString("en-US", { minimumFractionDigits: sum < 10000 ? 2 : 0, maximumFractionDigits: sum < 10000 ? 2 : 0 });
  const slots = [...kit.querySelectorAll(".game-kit__slot")].map((slot) => {
    const row = slot.querySelector(".game-kit__items");
    return { row, items: [...row.children], buttons: [...slot.querySelectorAll("[data-step]")], index: 0, target: 0 };
  });
  const sumOf = () => slots.reduce((sum, { items, index }) => sum + Number(items[index].dataset.amount), 0);
  let shown = sumOf();
  let frame;
  let latest = "";

  const count = () => {
    const from = shown;
    const to = sumOf();
    const start = performance.now();
    cancelAnimationFrame(frame);
    const step = (now) => {
      const time = still.matches ? 1 : Math.min(Math.max(now - start, 0) / 500, 1);
      shown = from + (to - from) * (1 - (1 - time) ** 3);
      total.textContent = format(shown);
      if (time < 1) frame = requestAnimationFrame(step);
      else spoken.textContent = latest + ", " + total.textContent;
    };
    frame = requestAnimationFrame(step);
  };
  const choose = (slot, index) => {
    slot.index = index;
    slot.items.forEach((item, position) => (item.inert = position !== index));
    slot.buttons[0].ariaDisabled = index === 0;
    slot.buttons[1].ariaDisabled = index === slot.items.length - 1;
  };
  // A picture loads as soon as its slot starts to turn to it, or stands next to the chosen one.
  const load = (slot, index) => slot.items[index]?.querySelector("img")?.setAttribute("loading", "eager");
  // The target counts quick presses that come while the row still turns.
  const turn = (slot, wanted) => {
    const index = (slot.target = Math.min(Math.max(wanted, 0), slot.items.length - 1));
    load(slot, index);
    slot.row.scrollTo({ left: index * slot.row.clientWidth, behavior: still.matches ? "auto" : "smooth" });
  };

  for (const slot of slots) {
    slot.items.forEach((item) => (item.hidden = false));
    slot.buttons[0].parentElement.hidden = false;
    slot.buttons.forEach((button) => button.addEventListener("click", () => turn(slot, slot.target + Number(button.dataset.step))));
    slot.row.addEventListener("scroll", () => {
      const index = Math.round(slot.row.scrollLeft / slot.row.clientWidth);
      if (index === slot.index || !slot.items[index]) return;
      choose(slot, index);
      latest = slot.items[index].querySelector(".game-kit__name").textContent.trim();
      load(slot, index - 1);
      load(slot, index + 1);
      label.textContent = slots.every((other) => other.index === 0) ? cheapest : kit.dataset.ownKit;
      count();
    }, { passive: true });
    slot.row.addEventListener("scrollend", () => (slot.target = slot.index));
    choose(slot, 0);
  }
  surprise.addEventListener("click", () => slots.forEach((slot) => turn(slot, Math.floor(Math.random() * slot.items.length))));
  surprise.hidden = false;
  kit.dataset.ready = "";
}
