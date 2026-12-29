/* size-budget-bytes: 4096 */
// The days in a row and the guess about tomorrow's price. Both live in this browser under the key "daily-game":
// {"version":1,"days":["2026-12-23"],"played":{"day":"2026-12-23","games":["higher-or-lower"]},"right":0,"total":0,
// "guess":{"day":"2026-12-23","path":"/play/higher-or-lower/","item":7,"prices":"2026-12-22","says":"more"}}.
// Nothing is stored before the visitor presses a guess; from then on every daily round played to its end counts.
const key = "daily-game";
const longestMemory = 400;
const oldestGuess = 10;
const holdTime = 1100;
const isStill = matchMedia("(prefers-reduced-motion: reduce)");

const readKey = (name, list) => {
  try {
    const kept = JSON.parse(localStorage.getItem(name));
    return kept?.version === 1 && Array.isArray(kept[list]) ? kept : null;
  } catch {
    return null;
  }
};
const read = () => readKey(key, "days");
const write = (kept) => {
  try {
    localStorage.setItem(key, JSON.stringify(kept));
    return true;
  } catch {
    return false;
  }
};
const move = (day, days) => new Date(Date.parse(day) + days * 864e5).toISOString().slice(0, 10);
const today = (newRoundHour) => new Date(Date.now() - newRoundHour * 36e5).toISOString().slice(0, 10);
const inARow = (days, day) => {
  const known = new Set(days);
  let at = known.has(day) ? day : move(day, -1);
  let count = 0;
  for (; known.has(at); at = move(at, -1)) count++;
  return count;
};
const timeOf = (moment) => {
  const isToday = moment.toDateString() === new Date().toDateString();
  return [isToday, moment.toLocaleTimeString([], { hour: "numeric", minute: "2-digit" })];
};

const mark = (kept, day, game) => {
  if (!kept.days.includes(day)) kept.days = [...kept.days, day].sort().slice(-longestMemory);
  if (!kept.played || kept.played.day < day) kept.played = { day, games: [] };
  if (kept.played.day === day && !kept.played.games.includes(game)) kept.played.games.push(game);
};

// Shows the link to the first daily game that was not played on that day; false when all were.
const offerNext = (place, kept, day) => {
  const isPlayed = ({ dataset }) => kept?.played?.day === day && kept.played.games.includes(dataset.dailyGame);
  const next = [...place.querySelectorAll("[data-daily-game]")].find((link) => !isPlayed(link));
  if (next) next.hidden = false;
  return Boolean(next);
};

const showDays = (result, kept) => {
  const place = result.querySelector("[data-days]");
  const { day } = result.dataset;
  const count = inARow(kept.days, day);
  const dots = document.createElement("span");
  dots.className = "price-game__week";
  dots.setAttribute("aria-hidden", "true");
  for (let back = 6; back >= 0; back--) {
    const dot = document.createElement("i");
    dot.classList.toggle("price-game__week-day--played", kept.days.includes(move(day, -back)));
    dots.append(dot);
  }
  const words = count > 1 ? place.dataset.many.replace("{0}", count) : place.dataset.first;
  place.replaceChildren(dots, words);
  place.hidden = false;
  const share = result.querySelector("[data-share-text]");
  if (count > 1 && share && !share.dataset.shareText.includes(words)) share.dataset.shareText += "\n" + words;
};

const showSaid = (result, panel, kept) => {
  const ask = panel.querySelector("[data-ask]");
  const note = panel.querySelector("[data-note]");
  const [isToday, time] = timeOf(new Date(result.dataset.next));
  ask.textContent = ask.dataset[kept.guess.says];
  note.textContent = (isToday ? note.dataset.today : note.dataset.tomorrow).replace("{0}", time);
  panel.classList.add("price-game__tomorrow--said");
  panel.querySelector(".price-game__guess").hidden = true;
  offerNext(panel, kept, result.dataset.day);
};

const finish = (result) => {
  const { daily, day } = result.dataset;
  if (!daily) return;
  const kept = read();
  if (kept) {
    mark(kept, day, daily);
    write(kept);
    showDays(result, kept);
  }
  const panel = result.querySelector("[data-tomorrow]");
  if (!panel) return;
  const { path, item, prices } = panel.dataset;
  const hasGuessed = kept?.guess?.day === day;
  // One guess a day: after a round of another game there is nothing more to ask.
  if (hasGuessed && (kept.guess.path !== path || kept.guess.item !== Number(item))) return;
  panel.hidden = false;
  result.classList.add("price-game__result--tomorrow");
  if (hasGuessed) return showSaid(result, panel, kept);
  // Keeps the room of the days, so that nothing moves under the finger.
  if (!kept) result.querySelector("[data-days]").hidden = false;
  panel.addEventListener("click", (event) => {
    const { says } = event.target.closest("[data-says]")?.dataset ?? {};
    if (!says) return;
    const now = read() ?? { version: 1, days: [], right: 0, total: 0 };
    mark(now, day, daily);
    now.guess = { day, path, item: Number(item), prices, says };
    if (!write(now)) {
      const note = panel.querySelector("[data-note]");
      note.textContent = note.dataset.blocked;
      return;
    }
    showSaid(result, panel, now);
    showDays(result, now);
    panel.querySelector("[data-ask]").focus({ preventScroll: true });
  });
};

// The answer to the guess of an earlier day, or null. It is news once, and stays on the front page for the rest of that day.
const readAnswer = async (kept, day) => {
  const { guess } = kept;
  if (!guess || guess.day >= day || (guess.outcome && guess.seenOn !== day)) return null;
  const address = new URL(guess.path, location.origin);
  if (address.origin !== location.origin || !address.pathname.startsWith("/play/")) return null;
  const isNews = !guess.outcome;
  address.search = new URLSearchParams({ handler: "Answer", round: guess.prices, item: guess.item, says: guess.says, price: guess.price ?? 0, first: isNews });
  const response = await fetch(address, { headers: { "X-Question-Shown": "1" } });
  const page = response.status === 200 && new DOMParser().parseFromString(await response.text(), "text/html");
  const answer = page && page.querySelector("[data-outcome]");
  if (!answer) {
    if (guess.day < move(day, -oldestGuess)) {
      delete kept.guess;
      write(kept);
    }
    return null;
  }
  if (isNews) {
    guess.outcome = answer.dataset.outcome;
    guess.seenOn = day;
    if (guess.outcome !== "same") {
      kept.total++;
      if (guess.outcome === "right") kept.right++;
    }
    write(kept);
  }
  return { answer: document.adoptNode(answer), isNews };
};

// At the start of a round the old price stands there for a moment; then it becomes the new one and the page turns green or red.
const reveal = (game, answer, kept) => {
  const track = game.querySelector(".price-game__track");
  const play = answer.querySelector("[data-play]");
  const tally = answer.querySelector("[data-tally]");
  if (kept.total > 1) {
    tally.textContent = tally.dataset.tally.replace("{0}", kept.right).replace("{1}", kept.total);
    tally.hidden = false;
  }
  track.inert = true;
  game.querySelector(".price-game__stage").append(answer);
  const keys = new AbortController();
  // The arrows answer the round, which lies underneath.
  addEventListener("keydown", (event) => event.key.startsWith("Arrow") && event.stopPropagation(), { capture: true, signal: keys.signal });
  setTimeout(() => {
    answer.querySelector("[data-price]").textContent = answer.dataset.nextPrice;
    answer.classList.add("price-game__reveal--known", "price-game__panel--" + answer.dataset.outcome);
  }, isStill.matches ? 0 : holdTime);
  answer.focus({ preventScroll: true });
  play.addEventListener("click", async () => {
    keys.abort();
    track.inert = false;
    answer.classList.add("price-game__reveal--gone");
    await Promise.allSettled(answer.getAnimations().map((animation) => animation.finished));
    answer.remove();
    track.querySelector("button")?.focus({ preventScroll: true });
  });
};

// The front page: what waits for someone who has been here before takes the place of the title.
const welcome = async (place) => {
  const day = today(place.dataset.newRoundHour);
  const kept = read();
  const list = readKey("watchlist", "entries")?.entries ?? [];
  const heading = place.querySelector("[data-return-heading]");
  const count = kept ? inARow(kept.days, day) : 0;
  if (count > 1) heading.textContent = heading.dataset.many.replace("{0}", count);
  // Someone who plays with the items of Old School RuneScape goes back to those.
  const own = kept?.guess?.path?.startsWith("/play/higher-or-lower-") && place.querySelector('[data-daily-game="higher-or-lower"]');
  if (own) own.href = kept.guess.path;
  const hasNext = kept && offerNext(place, kept, day);
  place.hidden = !hasNext && count < 2;
  await Promise.allSettled([
    kept && readAnswer(kept, day).then((found) => {
      if (!found) return;
      const { answer } = found;
      const price = answer.querySelector("[data-price]");
      price.textContent += " → " + answer.dataset.nextPrice;
      answer.querySelectorAll(".price-game__answer, .price-game__before").forEach((part) => part.remove());
      place.querySelector("[data-return-answer]").replaceChildren(answer);
      // A guess on the page of an item goes on there.
      const { itemPage } = answer.dataset;
      const again = place.querySelector("[data-return-again]");
      if (itemPage) {
        place.querySelectorAll("[data-daily-game]").forEach((link) => (link.hidden = true));
        again.href = itemPage;
        again.hidden = false;
      }
      place.hidden = false;
    }),
    list.length && showItems(place.querySelector("[data-return-items]"), list),
  ]);
  // Nothing waits: the title comes back.
  if (place.hidden) delete document.documentElement.dataset.returning;
};
const showItems = async (place, entries) => {
  // The day of the visit before this one, kept only while something is starred.
  const now = new Date().toISOString().slice(0, 10);
  let seen = {};
  try {
    seen = JSON.parse(localStorage.getItem("watchlist-seen")) ?? {};
    if (seen.on !== now) seen = { on: now, before: seen.on };
    localStorage.setItem("watchlist-seen", JSON.stringify(seen));
  } catch {
    // Without storage the last 24 hours are shown.
  }
  const response = await fetch(place.dataset.address + (seen.before ? "&since=" + seen.before : ""), {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ version: 1, entries }),
  });
  if (response.status !== 200) return;
  place.innerHTML = await response.text();
  place.parentElement.hidden = false;
};

const game = document.querySelector("#play");
const place = document.querySelector("[data-return]");
if (place) welcome(place);
if (game) {
  addEventListener("round-finished", ({ detail }) => finish(detail));
  const result = game.querySelector(".price-game__result");
  const kept = read();
  if (result) finish(result);
  else if (kept && !kept.guess?.outcome && !new URLSearchParams(location.search).has("answers")) {
    // An answer that comes after the first tap would cover the round: it waits on the front page instead.
    let isPlaying = false;
    ["pointerdown", "keydown"].forEach((name) => game.addEventListener(name, () => (isPlaying = true), { once: true }));
    readAnswer(kept, today(game.dataset.newRoundHour))
      .then((found) => found?.isNews && !isPlaying && reveal(game, found.answer, kept))
      .catch(() => {});
  }
}
