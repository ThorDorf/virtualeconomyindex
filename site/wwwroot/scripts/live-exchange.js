/* size-budget-bytes: 5120 */
// The sales in the page pass by, one after the other, over the five minutes until the next ones exist. Then those are fetched.
const minutes = 5 * 60 * 1000;
const largeLife = 5600;
const run = (stage) => {
  const field = stage.querySelector(".live-exchange__field");
  const total = stage.querySelector(".live-exchange__total strong");
  const label = stage.querySelector("[data-since]");
  const sound = stage.querySelector(".live-exchange__sound");
  const largePrice = Number(stage.dataset.large);
  let start = stage.dataset.start;
  let small, large, coins, spots, played, nextSmall, nextLarge, fetchAt;
  let counted = 0;
  let last = performance.now();
  let audio;

  const shuffle = (list) => {
    for (let i = list.length - 1; i > 0; i--) {
      const other = Math.floor(Math.random() * (i + 1));
      [list[i], list[other]] = [list[other], list[i]];
    }
    return list;
  };

  const load = () => {
    const sales = shuffle([...field.children]);
    const price = (sale) => Number(sale.dataset.price);
    large = sales.filter((sale) => price(sale) >= largePrice);
    small = sales.filter((sale) => price(sale) < largePrice);
    // The most expensive one comes early, while a new visitor is still looking.
    const first = large.reduce((best, sale) => (best && price(best) >= price(sale) ? best : sale), undefined);
    if (first) large = [first, ...large.filter((sale) => sale !== first)];
    coins = Number(field.dataset.coins);
    spots = [];
    played = 0;
    nextSmall = 0;
    nextLarge = 4500;
    fetchAt = minutes;
    prepare();
    small.pause = minutes / (small.length + 1);
    large.pause = Math.max(9000, minutes / (large.length + 1));
  };

  // A bell, lower the more an item costs.
  const ring = (price) => {
    if (!audio) return;
    const step = Math.max(0, Math.min(19, Math.round(19 - (Math.log10(price) - 3) * 3)));
    const pitch = 110 * 2 ** (([0, 2, 4, 7, 9][step % 5] + 12 * Math.floor(step / 5)) / 12);
    const length = price >= largePrice ? 4 : 1.6;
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
    for (const sale of [...small.slice(0, 6), ...large.slice(0, 2)]) sale.querySelector("img").loading = "eager";
  };

  const show = (sale, kind) => {
    if (!sale.querySelector("img").complete) return false;
    const price = Number(sale.dataset.price);
    const width = field.clientWidth;
    const height = field.clientHeight;
    const wide = width >= 800;
    if (kind === "large") {
      sale.style.setProperty("--live-size", `${Math.round(Math.min(width * 0.68, height * 0.58, 380))}px`);
    } else {
      const size = Math.round(Math.min(120, Math.max(56, 17 * (Math.log10(price) - 1.5))) * (wide ? 1.7 : 1));
      const halfWidth = Math.max(size, wide ? 196 : 132) / 2 + 6;
      const halfHeight = size / 2 + (wide ? 44 : 36);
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
    ring(price);
    return true;
  };

  const hide = (sale) => {
    delete sale.dataset.shown;
    delete sale.dataset.leaving;
  };

  field.addEventListener("animationend", (event) => hide(event.target));
  field.addEventListener("transitionend", (event) => event.target.dataset.leaving === "" && hide(event.target));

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
    } catch {
      // The source or the network is away for a moment: the next attempt follows.
    }
  };

  const frame = (now) => {
    // A tab in the background stands still, and so does its count.
    const passed = Math.min(now - last, 250);
    last = now;
    played += passed;
    if (played <= minutes) {
      counted += (coins * passed) / minutes;
      total.textContent = Math.round(counted).toLocaleString("en-US");
      if (large.length && played >= nextLarge) {
        for (const sale of field.querySelectorAll("[data-shown]")) sale.dataset.leaving = "";
        spots = [];
        const sale = large.shift();
        setTimeout(() => show(sale, "large"), 450);
        prepare();
        nextLarge = played + large.pause;
        nextSmall = played + largeLife;
      } else if (small.length && played >= nextSmall && (!large.length || played < nextLarge - 1200)) {
        const sale = small.shift();
        if (!show(sale, "small")) small.push(sale);
        prepare();
        // An empty field fills quickly.
        nextSmall = played + (spots.length < (field.clientWidth >= 800 ? 9 : 5) ? 350 : small.pause);
      }
    } else if (played >= fetchAt) {
      fetchAt = played + 20000;
      refresh();
    }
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

  label.textContent = label.dataset.since;
  stage.dataset.ready = "";
  load();
  requestAnimationFrame(frame);
};

if (!matchMedia("(prefers-reduced-motion: reduce)").matches) document.querySelectorAll('[data-enhance="live-exchange"]').forEach(run);
