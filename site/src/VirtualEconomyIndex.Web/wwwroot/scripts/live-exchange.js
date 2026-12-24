/* size-budget-bytes: 5120 */
// The sales in the page pass by, one after the other, over the five minutes until the next ones exist. Then those are fetched.
const minutes = 5 * 60 * 1000;
const largeLife = 5600;
// Then the sales in the page are older than any the source should have by now.
const stale = 17 * 60 * 1000;
const run = (stage) => {
  const field = stage.querySelector(".live-exchange__field");
  const total = stage.querySelector(".live-exchange__total strong");
  const label = stage.querySelector("[data-since]");
  const age = stage.querySelector("[data-minutes]");
  const sound = stage.querySelector(".live-exchange__sound");
  const largePrice = Number(stage.dataset.large);
  let start = stage.dataset.start;
  let small, large, spots, played, nextSmall, nextLarge, counts;
  let clock = 0;
  let fetchAt = 0;
  let counted = 0;
  let told = 0;
  let last = performance.now();
  let audio;

  const shuffle = (list) => {
    for (let i = list.length - 1; i > 0; i--) {
      const other = Math.floor(Math.random() * (i + 1));
      [list[i], list[other]] = [list[other], list[i]];
    }
    return list;
  };

  const oldness = () => Date.now() - start * 1000;
  const tellAge = () => {
    const passed = Math.max(1, Math.round(oldness() / 60000));
    age.textContent = (passed < 120 ? age.dataset.minutes : age.dataset.hours).replace("{0}", passed < 120 ? passed : Math.floor(passed / 60));
  };

  const load = (again) => {
    const sales = shuffle([...field.children]);
    const price = (sale) => Number(sale.dataset.price);
    large = sales.filter((sale) => price(sale) >= largePrice);
    small = sales.filter((sale) => price(sale) < largePrice);
    // The most expensive one opens the page.
    const first = large.reduce((best, sale) => (best && price(best) >= price(sale) ? best : sale), undefined);
    if (first) large = [first, ...large.filter((sale) => sale !== first)];
    spots = [];
    played = 0;
    nextSmall = 0;
    nextLarge = 0;
    // Old sales pass by again while the source is silent, but nothing is added up twice.
    counts = !again && oldness() < stale;
    if (counts) label.textContent = label.dataset.since;
    prepare();
    small.pause = minutes / (small.length + 1);
    large.pause = Math.max(9000, minutes / (large.length + 1));
  };

  // A bell, lower the more an item costs.
  const ring = (total, deep) => {
    if (!audio) return;
    const step = Math.max(0, Math.min(19, Math.round(19 - (Math.log10(total) - 6) * 6)));
    const pitch = 110 * 2 ** (([0, 2, 4, 7, 9][step % 5] + 12 * Math.floor(step / 5)) / 12);
    const length = deep ? 4 : 1.6;
    for (const [part, volume] of [[1, 0.16], [2.76, 0.04]]) {
      const tone = audio.createOscillator();
      const gain = audio.createGain();
      const now = audio.currentTime;
      tone.frequency.value = pitch * part;
      gain.gain.setValueAtTime(0, now);
      gain.gain.linearRampToValueAtTime(volume, now + 0.01);
      gain.gain.exponentialRampToValueAtTime(0.0001, now + length);
      tone.connect(gain).connect(audio.destination);
      tone.start(now);
      tone.stop(now + length);
    }
  };

  // The pictures of the next sales load ahead, so that none passes by without one.
  const prepare = () => {
    for (const sale of [...small.slice(0, 14), ...large.slice(0, 2)]) sale.querySelector("img").loading = "eager";
  };

  const show = (sale, kind) => {
    if (!sale.querySelector("img").complete) return false;
    const total = Number(sale.dataset.total);
    const width = field.clientWidth;
    const height = field.clientHeight;
    const wide = width >= 800;
    if (kind === "large") {
      sale.style.setProperty("--live-size", `${Math.round(Math.min(width * 0.68, height * 0.58, 380))}px`);
    } else {
      const size = Math.round(Math.min(120, Math.max(56, 56 + 36 * (Math.log10(total) - 6.5))) * (wide ? 1.7 : 1));
      const halfWidth = Math.max(size, wide ? 196 : 132) / 2 + 6;
      const halfHeight = size / 2 + (wide ? 66 : 50);
      spots = spots.filter((spot) => spot.end > played);
      let place;
      for (let attempt = 0; attempt < 40 && !place; attempt++) {
        const x = halfWidth + Math.random() * (width - 2 * halfWidth);
        const y = halfHeight + Math.random() * Math.max(0, height - 2 * halfHeight);
        if (spots.every((spot) => Math.abs(spot.x - x) > spot.halfWidth + halfWidth || Math.abs(spot.y - y) > spot.halfHeight + halfHeight)) place = { x, y };
      }
      if (!place) return false;
      spots.push({ ...place, halfWidth, halfHeight, end: played + (wide ? 13000 : 8000) });
      sale.style.setProperty("--live-size", `${size}px`);
      sale.style.left = `${place.x}px`;
      sale.style.top = `${place.y}px`;
    }
    sale.dataset.shown = kind;
    ring(total, kind === "large");
    // The count is what has passed by, not a clock.
    if (counts) counted += Number(sale.dataset.dollars || total);
    return true;
  };

  const hide = (sale) => {
    delete sale.dataset.shown;
    delete sale.dataset.leaving;
  };

  field.addEventListener("animationend", (event) => hide(event.target));

  const refresh = async () => {
    try {
      const response = await fetch(location.pathname, { cache: "no-store" });
      const next = new DOMParser().parseFromString(await response.text(), "text/html").querySelector("#live");
      if (!response.ok || !next || next.dataset.start === start) return;
      start = next.dataset.start;
      const list = next.querySelector(".live-exchange__field");
      field.dataset.coins = list.dataset.coins;
      field.replaceChildren(...list.children);
      load();
      tellAge();
    } catch {
      // The source or the network is away for a moment: the next attempt follows.
    }
  };

  const frame = (now) => {
    // A tab in the background stands still, and so does its count.
    const passed = Math.min(now - last, 250);
    last = now;
    played += passed;
    clock += passed;
    if (told < counted) {
      told = counted - told < 0.5 ? counted : told + (counted - told) * Math.min(1, passed / 200);
      total.textContent = (field.dataset.dollars ? "$" : "") + Math.round(told).toLocaleString("en-US");
    }
    if (played <= minutes) {
      if (large.length && played >= nextLarge && large[0].querySelector("img").complete) {
        const before = field.querySelectorAll("[data-shown]");
        for (const sale of before) sale.dataset.leaving = "";
        setTimeout(() => before.forEach(hide), 420);
        spots = [];
        const sale = large.shift();
        setTimeout(() => show(sale, "large"), before.length ? 450 : 0);
        prepare();
        nextLarge = played + large.pause;
        nextSmall = played + largeLife - 700;
      } else if (small.length && played >= nextSmall && (!large.length || (played > nextLarge ? played > nextLarge + 3000 : played < nextLarge - 1200))) {
        const sale = small.shift();
        if (!show(sale, "small")) small.push(sale);
        prepare();
        // An empty field fills quickly.
        nextSmall = played + (spots.length < (field.clientWidth >= 800 ? 9 : 5) ? 110 : small.pause);
      }
    }
    if (clock >= fetchAt && (played > minutes || !counts || oldness() > stale)) {
      // Not everybody at the same moment.
      fetchAt = clock + 25000 + Math.random() * 10000;
      refresh();
    }
    if (played > minutes + 9000) load(true);
    requestAnimationFrame(frame);
  };

  sound.hidden = false;
  sound.addEventListener("click", () => {
    if (audio) {
      audio.close();
      audio = undefined;
    } else {
      audio = new AudioContext();
      ring(largePrice);
    }
    sound.setAttribute("aria-pressed", Boolean(audio));
  });

  stage.dataset.ready = "";
  load();
  tellAge();
  setInterval(tellAge, 15000);
  requestAnimationFrame(frame);
};

if (!matchMedia("(prefers-reduced-motion: reduce)").matches) document.querySelectorAll('[data-enhance="live-exchange"]').forEach(run);
