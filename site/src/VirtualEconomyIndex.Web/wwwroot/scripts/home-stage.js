/* size-budget-bytes: 3072 */
// The stage of the home page, and that of one game, which only follows the pointer. When it opens, the line draws itself, the price runs through its days, and the item and the games
// rise as the line passes them. Then every game takes its turn; pointing at one shows it at once, and pointing at the line shows
// the price of that day.
const calm = matchMedia("(prefers-reduced-motion: reduce)").matches;
const openingTime = 1900;
const bendTime = 900;
const turnTime = 5200;
const width = 978;

const enhance = (stage) => {
  const line = stage.querySelector(".home-line");
  const dot = line.querySelector("circle");
  const links = [...stage.querySelectorAll("[data-game]")];
  const starOf = (link) => stage.querySelector(`[data-star="${link.dataset.game}"]`);
  const heightsOf = (link) => link.dataset.line.split(" ").filter(Boolean).map((height) => 94 - height * 0.88);
  const games = links.filter(starOf);
  let current = links.find((link) => link.classList.contains("is-shown"));
  if (!current) return;

  let heights = heightsOf(current);
  let days = current.dataset.days.split("|");
  let frame, timer, isOpening;

  const at = (list, share) => {
    const place = share * (list.length - 1);
    const before = Math.floor(place);
    return list[before] + ((list[before + 1] ?? list[before]) - list[before]) * (place - before);
  };
  const draw = (list) => {
    heights = list;
    const points = list.map((height, day) => `${((day * width) / (list.length - 1)).toFixed(1)},${height.toFixed(1)}`).join(" ");
    line.querySelector("polyline").setAttribute("points", points);
    line.querySelector("polygon").setAttribute("points", `0,101 ${points} 1000,${list.at(-1)} 1000,101`);
  };

  const tag = () => starOf(current).querySelector(".home-star__tag");
  const show = (share) => {
    if (days.length < 2) return;
    const price = tag().querySelector("[data-price]");
    const note = tag().querySelector("[data-note]");
    price.now ??= price.textContent;
    note.now ??= note.innerHTML;
    const day = Math.round(share * (days.length - 1));
    const ago = days.length - 1 - day;
    price.textContent = ago ? days[day] : price.now;
    if (ago) note.textContent = (ago > 1 ? tag().dataset.daysAgo : tag().dataset.dayAgo).replace("{0}", ago);
    else note.innerHTML = note.now;
    dot.setAttribute("cx", (share * width) / 10 + "%");
    dot.setAttribute("cy", at(heights, share) + "%");
  };

  const animate = (time, step, done) => {
    const start = performance.now();
    const next = (now) => {
      const share = Math.min(1, Math.max(0, (now - start) / time));
      step(share);
      if (share < 1) frame = requestAnimationFrame(next);
      else done?.();
    };
    cancelAnimationFrame(frame);
    frame = requestAnimationFrame(next);
  };

  const endOpening = () => {
    if (!isOpening) return;
    isOpening = false;
    cancelAnimationFrame(frame);
    delete stage.dataset.opening;
    show(1);
  };

  const choose = (link) => {
    endOpening();
    if (link === current) return;
    show(1);
    starOf(current).hidden = true;
    current.classList.remove("is-shown");
    current = link;
    current.classList.add("is-shown");
    starOf(current).hidden = false;
    stage.dataset.changed = "";
    stage.dataset.light = link.dataset.light;
    days = link.dataset.days.split("|");
    const next = heightsOf(link);
    line.classList.toggle("home-line--flat", next.length < 2);
    if (next.length < 2) return;
    const from = next.map((_, day) => (heights.length ? at(heights, day / (next.length - 1)) : 60));
    const bend = (share) => {
      draw(next.map((height, day) => from[day] + (height - from[day]) * (1 - (1 - share) ** 4)));
      show(1);
    };
    if (calm) bend(1);
    else animate(bendTime, bend);
  };

  const after = () => games[(games.indexOf(current) + 1) % games.length];
  const turn = () => {
    clearInterval(timer);
    if (calm || games.length < 2) return;
    // The picture of the next game is there before its turn.
    const prepare = () => (starOf(after()).querySelector("img").loading = "eager");
    prepare();
    timer = setInterval(() => {
      if (document.hidden || scrollY > innerHeight / 2) return;
      choose(after());
      prepare();
    }, turnTime);
  };

  games.forEach((link) => {
    const pick = () => {
      clearInterval(timer);
      choose(link);
    };
    link.addEventListener("pointerenter", (event) => event.pointerType === "mouse" && pick());
    link.addEventListener("focus", pick);
  });
  const choice = stage.querySelector(".home-games");
  choice?.addEventListener("pointerleave", turn);

  const scene = stage.querySelector(".home-stage__scene");
  scene.addEventListener("pointermove", (event) => {
    if (isOpening || days.length < 2 || event.target.closest(".home-star__tag, .home-stage__text")) return;
    clearInterval(timer);
    show(Math.min(1, Math.max(0, event.clientX / scene.clientWidth / (width / 1000))));
  });
  scene.addEventListener("pointerleave", () => {
    if (isOpening) return;
    show(1);
    turn();
  });

  const hasOpened = performance.getEntriesByType("navigation")[0]?.type === "back_forward";
  if (!choice || calm || document.hidden || hasOpened || heights.length < 2) return turn();
  isOpening = true;
  stage.dataset.opening = "";
  const item = starOf(current).querySelector(".home-star__item");
  const middle = (part, share) => (part.offsetLeft + part.offsetWidth * share) / stage.offsetWidth;
  const rising = [[item, middle(item, 0.3)], ...links.map((link) => [link, middle(link, 0.5)])];
  animate(
    openingTime,
    (share) => {
      const drawn = share < 0.5 ? 2 * share * share : 1 - (2 - 2 * share) ** 2 / 2;
      line.style.setProperty("--drawn", (drawn * width) / 10 + "%");
      show(drawn);
      rising.forEach(([part, place]) => drawn >= Math.min(place, 0.98) && (part.dataset.risen = ""));
    },
    () => {
      // The last ones finish rising first.
      setTimeout(endOpening, 800);
      turn();
    },
  );
};

const budget = (section) => {
  const slider = section.querySelector("input");
  const output = section.querySelector("output");
  // From $1 to $10,000 in round steps: the same way along the slider multiplies the sum by the same number.
  const sumAt = (place) => {
    const sum = 10 ** (place / 25);
    const step = 10 ** Math.floor(Math.log10(sum));
    return Math.round(sum / step) * step;
  };
  slider.value = 25 * Math.log10(section.dataset.amount);
  slider.hidden = false;
  slider.addEventListener("input", () => {
    const sum = sumAt(slider.value);
    slider.style.setProperty("--at", slider.value + "%");
    output.textContent = "$" + sum.toLocaleString("en-US");
    section.querySelectorAll("li").forEach((game) => {
      const items = [...game.querySelectorAll("a")];
      const best = items.findLast((item) => item.dataset.price <= sum);
      items.forEach((item) => (item.hidden = item !== best));
      if (!best) return;
      const count = Math.floor(sum / best.dataset.price);
      const times = best.querySelector("strong");
      times.hidden = count < 2;
      times.textContent = count + " ×";
    });
  });
};

document.querySelectorAll('[data-enhance="home-stage"]').forEach(enhance);
document.querySelectorAll('[data-enhance="home-budget"]').forEach(budget);
