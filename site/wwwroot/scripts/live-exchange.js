/* size-budget-bytes: 6144 */
// The sales in the page pass by over the five minutes until the next ones exist. Then those are fetched. The source gives one
// number per item, so an item that was sold many times passes by in parts, which together are that number.
const minutes = 5 * 60 * 1000;
const largeLife = 4600;
// More would leave no time for the others.
const mostLarge = 14;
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
  let small, large, played, nextSmall, nextLarge, counts;
  let places = [];
  let columns, rows, seconds, pace, measuredWidth, measuredHeight;
  let clock = 0;
  let fetchAt = 0;
  let counted = 0;
  let told = 0;
  let last = performance.now();
  let audio;

  const most = Number(stage.dataset.pace) / 60;
  const least = Number(stage.dataset.seconds);
  const wide = () => field.clientWidth >= 800;

  // Every sale gets a place of its own. The more places there are, the faster sales come; on a very large screen they stay longer.
  const measure = () => {
    measuredWidth = field.clientWidth;
    measuredHeight = field.clientHeight;
    columns = Math.max(2, Math.floor(field.clientWidth / (wide() ? 204 : 124)));
    rows = Math.max(1, Math.floor(field.clientHeight / (wide() ? 190 : 150)));
    const used = columns * rows * 0.85;
    pace = Math.min(most, used / least);
    seconds = used / pace;
    places = [];
  };

  // Splits the largest amounts first, until there are enough sales, and spreads the parts of an item over the five minutes.
  const split = (sales, wanted, mostParts) => {
    const items = sales.map((sale) => ({ sale, count: Number(sale.dataset.count), total: Number(sale.dataset.total), parts: 1 }));
    for (let number = items.length; number < wanted; number++) {
      const next = items.filter((item) => item.parts < Math.min(item.count, mostParts)).reduce((best, item) => (best && best.total / best.parts >= item.total / item.parts ? best : item), undefined);
      if (!next) break;
      next.parts++;
    }
    return items
      .flatMap(({ sale, count, parts }) => {
        const weights = Array.from({ length: parts }, () => 0.25 + Math.random() * 1.5);
        let weight = weights.reduce((sum, one) => sum + one, 0);
        let left = count;
        return weights.map((one, index) => {
          // Every later part keeps at least one, and the last takes what is left.
          const after = parts - index - 1;
          const taken = after ? Math.min(left - after, Math.max(1, Math.round((left * one) / weight))) : left;
          left -= taken;
          weight -= one;
          return { sale, count: taken, share: taken / count, at: (index + Math.random()) / parts };
        });
      })
      .sort((one, other) => one.at - other.at);
  };

  const oldness = () => Date.now() - start * 1000;
  const tellAge = () => {
    const passed = Math.max(1, Math.round(oldness() / 60000));
    age.textContent = (passed < 120 ? age.dataset.minutes : age.dataset.hours).replace("{0}", passed < 120 ? passed : Math.floor(passed / 60));
  };

  const load = (again) => {
    measure();
    const sales = [...field.querySelectorAll("li:not([data-shown])")];
    const price = (sale) => Number(sale.dataset.price);
    large = split(sales.filter((sale) => price(sale) >= largePrice), mostLarge, mostLarge);
    // The most expensive one opens the page.
    const first = large.reduce((best, part) => (best && price(best.sale) >= price(part.sale) ? best : part), undefined);
    if (first) large = [first, ...large.filter((part) => part !== first)];
    small = split(sales.filter((sale) => price(sale) < largePrice), pace * (minutes - large.length * largeLife) / 1000, Number(stage.dataset.parts));
    played = 0;
    nextSmall = 0;
    nextLarge = 0;
    // Old sales pass by again while the source is silent, but nothing is added up twice.
    counts = !again && oldness() < stale;
    if (counts) label.textContent = label.dataset.since;
    prepare();
    large.pause = Math.max(9000, minutes / (large.length + 1));
  };

  // A bell, lower the more an item costs.
  const ring = (total, deep) => {
    if (!audio) return;
    const step = Math.max(0, Math.min(19, Math.round(19 - (Math.log10(total) - 6) * 6)));
    const pitch = 110 * 2 ** (([0, 2, 4, 7, 9][step % 5] + 12 * Math.floor(step / 5)) / 12);
    const length = deep ? 4 : 1.1;
    for (const [part, volume] of deep ? [[1, 0.16], [2.76, 0.04]] : [[1, 0.07], [2.76, 0.015]]) {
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
    for (const { sale } of [...small.slice(0, 30), ...large.slice(0, 2)]) sale.querySelector("img").loading = "eager";
  };

  const dollarsOf = (dollars) => "$" + (dollars >= 100 ? Math.round(dollars).toLocaleString("en-US") : dollars.toFixed(2));

  const show = ({ sale, count, share }, kind) => {
    const total = Number(sale.dataset.total) * share;
    const dollars = Number(sale.dataset.dollars || 0) * share;
    const shown = sale.cloneNode(true);
    const width = field.clientWidth;
    const height = field.clientHeight;
    if (kind === "large") {
      shown.style.setProperty("--live-size", `${Math.round(Math.min(width * 0.68, height * 0.58, 380))}px`);
    } else {
      const free = freePlaces();
      const place = free[Math.floor(Math.random() * free.length)];
      places[place] = shown;
      const across = width / columns;
      const down = height / rows;
      const room = down - (wide() ? 104 : 82);
      const size = Math.round(Math.min(room, (wide() ? 74 : 50) + 22 * Math.max(0, Math.log10(total) - 6)));
      // A little off the middle of its place, as far as there is room.
      const loose = (space) => (Math.random() - 0.5) * Math.max(0, space);
      shown.style.setProperty("--live-size", `${size}px`);
      shown.style.setProperty("--live-seconds", `${seconds}s`);
      shown.style.left = `${((place % columns) + 0.5) * across + loose(across - (wide() ? 200 : 122))}px`;
      shown.style.top = `${(Math.floor(place / columns) + 0.5) * down + loose(room - size)}px`;
    }
    shown.querySelector("span").textContent = count > 1 ? field.dataset.several.replace("{0}", count.toLocaleString("en-US")).replace("{1}", sale.dataset.name) : sale.dataset.name;
    if (dollars) shown.querySelector("strong").textContent = dollarsOf(dollars);
    shown.querySelector("small").textContent = field.dataset.coinText.replace("{0}", Math.round(total).toLocaleString("en-US"));
    shown.dataset.shown = kind;
    field.append(shown);
    ring(total, kind === "large");
    // The count is what has passed by, not a clock.
    if (counts) counted += dollars || total;
  };

  const freePlaces = () => Array.from({ length: columns * rows }, (_, place) => place).filter((place) => !places[place]?.isConnected);
  const loaded = ({ sale }) => sale.querySelector("img").complete;

  field.addEventListener("animationend", (event) => event.target.remove());

  const refresh = async () => {
    try {
      const response = await fetch(location.pathname, { cache: "no-store" });
      const next = new DOMParser().parseFromString(await response.text(), "text/html").querySelector("#live");
      if (!response.ok || !next || next.dataset.start === start) return;
      start = next.dataset.start;
      const list = next.querySelector(".live-exchange__field");
      field.dataset.coins = list.dataset.coins;
      field.querySelectorAll("li:not([data-shown])").forEach((sale) => sale.remove());
      field.prepend(...list.children);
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
      if (large.length && played >= nextLarge && loaded(large[0])) {
        const before = field.querySelectorAll("[data-shown]");
        for (const sale of before) sale.dataset.leaving = "";
        setTimeout(() => before.forEach((sale) => sale.remove()), 420);
        const part = large.shift();
        setTimeout(() => show(part, "large"), before.length ? 450 : 0);
        prepare();
        nextLarge = played + large.pause;
        nextSmall = played + largeLife;
      } else if (small.length && played >= nextSmall && (!large.length || played < nextLarge - 600 || played > nextLarge + 3000)) {
        const free = freePlaces().length;
        // Not an item that is on the screen already, if there is another.
        const names = new Set(places.filter((shown) => shown?.isConnected).map((shown) => shown.dataset.name));
        let index = small.findIndex((part) => loaded(part) && !names.has(part.sale.dataset.name));
        if (index < 0) index = small.findIndex(loaded);
        if (free && index >= 0) {
          show(small.splice(index, 1)[0], "small");
          prepare();
          // An empty field fills quickly. After that sales come as on a market, now two at once, now none for a moment.
          const pause = (minutes - played - large.length * largeLife) / (small.length + 1);
          nextSmall = played + (free > columns * rows * 0.4 ? 90 : pause * (0.3 + Math.random() * 1.4));
        }
      }
    }
    if (clock >= fetchAt && (played > minutes || !counts || oldness() > stale)) {
      // Not everybody at the same moment.
      fetchAt = clock + 25000 + Math.random() * 10000;
      refresh();
    }
    if (played > minutes + 4000) load(true);
    requestAnimationFrame(frame);
  };

  sound.hidden = false;
  sound.addEventListener("click", () => {
    if (audio) {
      audio.close();
      audio = undefined;
    } else {
      audio = new AudioContext();
      ring(largePrice, true);
    }
    sound.setAttribute("aria-pressed", Boolean(audio));
  });

  stage.dataset.ready = "";
  load();
  addEventListener("resize", () => {
    if (field.clientWidth !== measuredWidth || field.clientHeight !== measuredHeight) measure();
  });
  tellAge();
  setInterval(tellAge, 15000);
  requestAnimationFrame(frame);
};

if (!matchMedia("(prefers-reduced-motion: reduce)").matches) document.querySelectorAll('[data-enhance="live-exchange"]').forEach(run);
