/* size-budget-bytes: 3072 */
// What all price games share: sounds, sparks, points and right answers in a row. The games only say what happens, as events on the
// window: "game-tick" while a number runs, "game-answer" when the outcome shows, "question-shown", "round-finished".
// Every sound is made here, none is loaded. Nothing is stored but the choice to be silent, and the best round of a visitor who
// already keeps the days in a row (daily-game.js).
const soundKey = "game-sound";
const keptKey = "daily-game";
const pointsPerAnswer = 100;
const largestFactor = 5;
const largestSpeedBonus = 50;
const fuseTime = 6000;
const isStill = matchMedia("(prefers-reduced-motion: reduce)");
const game = document.querySelector("#play");
const hud = document.querySelector("[data-hud]");
const place = hud.querySelector("[data-points]");
const row = hud.querySelector("[data-row]");
const soundButton = hud.querySelector("[data-sound]");
const storage = (work) => {
  try {
    return work(localStorage);
  } catch {
    return null;
  }
};

// Sound: a tone with a short attack that fades, and a burst of noise.
let audio = null;
let isLoud = storage((kept) => kept.getItem(soundKey)) !== "off";
const wake = () => {
  if (!isLoud) return;
  audio ??= new AudioContext();
  if (audio.state === "suspended") audio.resume();
};
const play = (source, volume, after, length) => {
  const gain = audio.createGain();
  const start = audio.currentTime + after;
  gain.gain.setValueAtTime(0.0001, start);
  gain.gain.exponentialRampToValueAtTime(volume, start + 0.008);
  gain.gain.exponentialRampToValueAtTime(0.0001, start + length);
  source.connect(gain).connect(audio.destination);
  source.start(start);
  source.stop(start + length);
};
const tone = (pitch, length, { volume = 0.12, shape = "triangle", after = 0, slide } = {}) => {
  if (!isLoud || audio?.state !== "running") return;
  const source = new OscillatorNode(audio, { type: shape, frequency: pitch });
  if (slide) source.frequency.exponentialRampToValueAtTime(slide, audio.currentTime + after + length);
  play(source, volume, after, length);
};
// Steps of a scale in which every note fits every other one.
const note = (step) => 523.25 * 2 ** (Math.floor(step / 5) + [0, 2, 4, 7, 9][step % 5] / 12);

const sounds = {
  tap: () => tone(320, 0.07, { slide: 180, volume: 0.16 }),
  tick: (part) => tone(500 + 900 * part, 0.035, { shape: "square", volume: 0.025 }),
  right: (count) => [0, 2, 4].forEach((step, index) => tone(note(count - 1 + step), 0.32, { after: index * 0.06 })),
  wrong: () => {
    tone(190, 0.32, { shape: "sawtooth", volume: 0.09, slide: 70 });
    tone(90, 0.28, { shape: "sine", volume: 0.3, slide: 40 });
  },
  star: (index) => [0, 4].forEach((step) => tone(note(index * 2 + step), 0.5, { volume: 0.1 })),
  end: () => [0, 2, 4, 5, 7].forEach((step, index) => tone(note(step), 0.6, { after: index * 0.07, volume: 0.08 })),
};

// Sparks: small lights that fly apart, fall and go out, on a sheet over the page that is there only while they fly.
const colours = ["#ffd34d", "#ffffff", "#4be38a", "#ffa62b"];
let sheet = null;
let sparks = [];
const draw = (now) => {
  const { canvas } = sheet;
  const passed = Math.min(0.04, (now - sheet.last) / 1000 || 0.016);
  sheet.last = now;
  sheet.clearRect(0, 0, canvas.width, canvas.height);
  sparks = sparks.filter((spark) => (spark.life -= passed) > 0 && spark.y < canvas.height + 40);
  for (const spark of sparks) {
    spark.fall += 1500 * sheet.scale * passed;
    spark.x += spark.drift * passed;
    spark.y += spark.fall * passed;
    spark.turn += spark.spin * passed;
    sheet.globalAlpha = Math.min(1, spark.life * 2.5);
    sheet.fillStyle = spark.colour;
    // Seen from the side as it turns, a piece grows thin and wide again.
    const width = spark.size * Math.abs(Math.cos(spark.turn));
    sheet.fillRect(spark.x - width / 2, spark.y - spark.size / 2, width, spark.size);
  }
  if (sparks.length) return requestAnimationFrame(draw);
  canvas.remove();
  sheet = null;
};
const burst = (x, y, count, force = 1) => {
  if (isStill.matches) return;
  const isRunning = sheet !== null;
  if (!isRunning) {
    const canvas = document.createElement("canvas");
    canvas.className = "game-sparks";
    const scale = Math.min(2, devicePixelRatio);
    canvas.width = innerWidth * scale;
    canvas.height = innerHeight * scale;
    document.body.append(canvas);
    sheet = canvas.getContext("2d");
    sheet.scale = scale;
    sheet.last = performance.now();
  }
  const { scale } = sheet;
  for (let index = 0; index < count; index++) {
    const angle = Math.random() * 2 * Math.PI;
    const speed = (200 + Math.random() * 620) * force * scale;
    sparks.push({
      x: x * scale,
      y: y * scale,
      drift: Math.cos(angle) * speed,
      fall: Math.sin(angle) * speed - 380 * force * scale,
      size: (5 + Math.random() * 8) * scale,
      turn: angle,
      spin: 6 + Math.random() * 10,
      life: 0.7 + Math.random() * 0.8,
      colour: colours[index % colours.length],
    });
  }
  if (!isRunning) requestAnimationFrame(draw);
};
const middleOf = (element) => {
  const box = element.getBoundingClientRect();
  return [box.left + box.width / 2, box.top + box.height / 2];
};

let points = 0;
let inARow = 0;
let shownAt = performance.now();
const say = (number) => Math.round(number).toLocaleString("en-US");
const roll = (element, from, to, time = 450, write = say) => {
  const start = performance.now();
  const step = (now) => {
    const part = isStill.matches ? 1 : Math.min(1, Math.max(0, now - start) / time);
    element.textContent = write(from + (to - from) * (1 - (1 - part) ** 3));
    if (part < 1) requestAnimationFrame(step);
  };
  step(start);
};
const pop = (element) => !isStill.matches && element.animate([{ scale: 1 }, { scale: 1.35 }, { scale: 1 }], { duration: 260, easing: "ease-out" });
const add = (isRight, bonus) => {
  inARow = isRight ? inARow + 1 : 0;
  const gained = isRight ? pointsPerAnswer * Math.min(inARow, largestFactor) + bonus : 0;
  points += gained;
  return gained;
};
const showRow = () => {
  row.textContent = "×" + inARow;
  row.hidden = inARow < 2;
  game.dataset.row = Math.min(inARow, largestFactor);
};
const placeHud = () => {
  const bar = game.querySelector(".price-game__bar:not(.price-game__bar--result)");
  hud.hidden = !bar;
  bar?.append(hud);
  // Trade offer counts in money: its purse stands where the points would.
  const purse = bar?.querySelector(":scope > [data-purse]");
  if (purse) (hud.querySelector("[data-purse]") ?? place).replaceWith(purse);
  shownAt = performance.now();
};
const start = () => {
  points = inARow = 0;
  game.querySelectorAll(".price-game__marks .price-game__mark--right, .price-game__marks .price-game__mark--wrong").forEach((mark) => add(mark.matches(".price-game__mark--right"), 0));
  place.textContent = say(points);
  showRow();
  placeHud();
};

addEventListener("question-shown", placeHud);
addEventListener("game-tick", ({ detail }) => sounds.tick(detail));
addEventListener("game-answer", ({ detail: { isRight, at, tappedAt, purse } }) => {
  const left = 1 - (tappedAt - shownAt) / fuseTime;
  const before = points;
  const gained = add(isRight, 5 * Math.round((largestSpeedBonus * Math.min(1, Math.max(0, left))) / 5));
  const [x, y] = middleOf(at);
  showRow();
  navigator.vibrate?.(isRight ? 18 : [45, 40, 45]);
  if (isRight) {
    sounds.right(inARow);
    burst(x, y, 26 + 14 * Math.min(inARow, largestFactor));
    pop(row);
  } else {
    sounds.wrong();
    if (!isStill.matches) game.querySelector(".price-game__stage").animate([0, -14, 12, -8, 5, 0].map((move) => ({ transform: `translateX(${move}px)` })), 340);
  }
  if (purse !== undefined) {
    const target = hud.querySelector("[data-purse]");
    if (target.textContent === purse) return;
    const valueOf = (text) => Number(text.replace(/[^\d.]/g, ""));
    const digits = { minimumFractionDigits: 2, maximumFractionDigits: 2 };
    // From a loss to a gain it starts at zero again.
    const from = target.textContent[0] === purse[0] ? valueOf(target.textContent) : 0;
    roll(target, from, valueOf(purse), 600, (value) => purse.replace(/\d[\d,]*(\.\d+)?/, value.toLocaleString("en-US", digits)));
    setTimeout(() => (target.textContent = purse), 650);
    pop(target);
    return;
  }
  if (!gained) return;
  roll(place, before, points);
  pop(place);
  if (isStill.matches) return;
  // What the answer brought flies from the item to the points.
  const label = document.createElement("b");
  label.className = "game-gain";
  label.textContent = "+" + gained;
  document.body.append(label);
  const [toX, toY] = middleOf(place);
  const at0 = `translate(${x}px, ${y}px) translate(-50%, -50%)`;
  label
    .animate(
      [
        { transform: at0 + " scale(0.3)", opacity: 0 },
        { transform: at0 + " scale(1.15)", opacity: 1, offset: 0.2 },
        { transform: at0 + " scale(1)", opacity: 1, offset: 0.55, easing: "ease-in" },
        { transform: `translate(${toX}px, ${toY}px) translate(-50%, -50%) scale(0.3)`, opacity: 0.4 },
      ],
      850,
    )
    .finished.finally(() => label.remove());
});

// The end: the stars come one after the other, then the points, then the shower.
addEventListener("round-finished", ({ detail: result }) => {
  const stars = result.querySelectorAll(".game-stars__star--won");
  hud.hidden = true;
  delete game.dataset.row;
  sounds.end();
  stars.forEach((star, index) =>
    setTimeout(() => {
      sounds.star(index);
      burst(...middleOf(star), 26, 0.7);
      navigator.vibrate?.(12);
    }, 650 + index * 300),
  );
  if (stars.length === 3) [0.2, 0.5, 0.8].forEach((part, index) => setTimeout(() => burst(innerWidth * part, innerHeight * 0.3, 70, 1.3), 1500 + index * 140));
  const total = result.querySelector("[data-total]");
  if (!total) return;
  const record = total.querySelector("[data-record]");
  total.hidden = false;
  setTimeout(() => roll(total.querySelector("b"), 0, points, 900), 500);
  storage((kept) => {
    const own = JSON.parse(kept.getItem(keptKey));
    if (own?.version !== 1) return;
    const name = location.pathname;
    const former = own.best?.[name] ?? 0;
    if (former) record.textContent = points > former ? record.dataset.new : record.dataset.former.replace("{0}", say(former));
    record.hidden = !former;
    if (points <= former) return;
    own.best = { ...own.best, [name]: points };
    kept.setItem(keptKey, JSON.stringify(own));
  });
});

// "Play again" starts the next round on the spot. A failed request opens its page.
const again = async (link) => {
  try {
    const response = await fetch(link.href);
    const next = response.ok && new DOMParser().parseFromString(await response.text(), "text/html").querySelector("#play");
    if (!next?.querySelector("form")) throw new Error(link.href);
    ["outcome", "price"].forEach((name) => (name in next.dataset ? (game.dataset[name] = next.dataset[name]) : delete game.dataset[name]));
    game.replaceChildren(...next.children);
    history.replaceState(null, "", link.href);
    scrollTo({ top: 0 });
    start();
    dispatchEvent(new Event("round-started"));
    game.querySelector("form button").focus({ preventScroll: true });
  } catch {
    location.href = link.href;
  }
};
document.addEventListener(
  "click",
  (event) => {
    wake();
    const pressed = event.target.closest?.("#play button, #play a");
    if (!pressed) return;
    sounds.tap();
    const isPlain = !event.metaKey && !event.ctrlKey && !event.shiftKey && !event.altKey;
    if (isPlain && pressed.matches(".price-game__actions a") && new URL(pressed.href).pathname === location.pathname) {
      event.preventDefault();
      again(pressed);
    }
  },
  true,
);
document.addEventListener("keydown", wake, true);

const showSound = () => soundButton.setAttribute("aria-pressed", isLoud);
soundButton.addEventListener("click", () => {
  isLoud = !isLoud;
  storage((kept) => (isLoud ? kept.removeItem(soundKey) : kept.setItem(soundKey, "off")));
  showSound();
  wake();
});
showSound();
start();
