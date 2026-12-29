/* size-budget-bytes: 1024 */
// The guess about an item on its own page. It is the one guess of the day that daily-game.js knows, under the same key, so the
// front page has the answer. Nothing is stored before a button is pressed.
const key = "daily-game";
const place = document.querySelector("[data-price-guess]");
const { path, item, prices, price, day, answerAt } = place.dataset;
const ask = place.querySelector("[data-ask]");
const note = place.querySelector("[data-note]");

const read = () => {
  try {
    const kept = JSON.parse(localStorage.getItem(key));
    return kept?.version === 1 && Array.isArray(kept.days) ? kept : null;
  } catch {
    return null;
  }
};

const showSaid = ({ says }) => {
  const moment = new Date(answerAt);
  const isToday = moment.toDateString() === new Date().toDateString();
  ask.textContent = ask.dataset[says];
  note.textContent = note.dataset[isToday ? "today" : "tomorrow"].replace("{0}", moment.toLocaleTimeString([], { hour: "numeric", minute: "2-digit" }));
  place.querySelector("[data-buttons]").hidden = true;
};

const guess = read()?.guess;
const isAnswered = guess?.day === day;
// One guess a day: whoever guessed another item today has nothing to press here.
if (!isAnswered || (guess.item === Number(item) && guess.path === path)) {
  place.hidden = false;
  if (isAnswered) showSaid(guess);
}

place.addEventListener("click", (event) => {
  const { says } = event.target.closest("[data-says]")?.dataset ?? {};
  if (!says) return;
  const kept = read() ?? { version: 1, days: [], right: 0, total: 0 };
  if (!kept.days.includes(day)) kept.days = [...kept.days, day].sort();
  kept.guess = { day, path, item: Number(item), prices, price, says };
  try {
    localStorage.setItem(key, JSON.stringify(kept));
  } catch {
    note.textContent = note.dataset.blocked;
    return;
  }
  showSaid(kept.guess);
  ask.focus({ preventScroll: true });
});
