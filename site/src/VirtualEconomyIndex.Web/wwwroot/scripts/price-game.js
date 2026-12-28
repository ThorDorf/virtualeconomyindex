/* size-budget-bytes: 3072 */
// Higher or lower without a new page. While a visitor thinks, the page behind each answer is fetched with its picture. After the
// answer the price climbs towards the known one, passes that line or stays under it, its half turns green or red, and the next half moves in. A failed request opens the page itself.
const countTime = 500;
const climbTime = 1150;
// How high in its half the line of the known price lies.
const lineLevel = 0.56;
const holdTime = 800;
const slideTime = 500;
const isStill = matchMedia("(prefers-reduced-motion: reduce)");
const wait = (time) => new Promise((done) => setTimeout(done, time));
const game = document.querySelector("#play");
const pages = new Map();
let isBusy = false;

const read = (address, isShown) => {
  if (!pages.has(address)) {
    pages.set(address, fetch(address, { headers: isShown ? { "X-Question-Shown": "1" } : {} }).then(async (response) => {
      const page = response.ok && new DOMParser().parseFromString(await response.text(), "text/html");
      if (!page?.querySelector("#play[data-price]")) throw new Error(address);
      await Promise.race([wait(3000), Promise.allSettled([...page.querySelectorAll("#play image")].map((picture) => {
        const ahead = new Image();
        ahead.src = picture.getAttribute("href");
        return ahead.decode();
      }))]);
      return page;
    }));
  }
  return pages.get(address);
};
const addressOf = (button) => {
  const fields = new URLSearchParams(new FormData(button.form));
  fields.append(button.name, button.value);
  return button.form.action + "?" + fields;
};
const answers = () => [...game.querySelectorAll(".price-game__choices button")];
// One of the two requests says that this question was reached, for the counter of answered questions.
const prepare = () => answers().forEach((button, index) => read(addressOf(button), index === 0).catch(() => {}));

// The amount inside the text, such as 12.50 in "$12.50" and 1,250 in "1,250 gp"; what stands around it stays.
const amount = /\d[\d,]*(\.\d+)?/;
const countUp = (place, text) => new Promise((done) => {
  const found = text.match(amount);
  const finish = () => {
    place.textContent = text;
    done();
  };
  if (isStill.matches || !found) return finish();
  const value = Number(found[0].replaceAll(",", ""));
  const decimals = Math.max((found[1]?.length ?? 1) - 1, 0);
  const digits = { minimumFractionDigits: decimals, maximumFractionDigits: decimals };
  const start = performance.now();
  // The timer ends the count in a tab in the background too.
  setTimeout(finish, countTime);
  const step = (now) => {
    const part = Math.max(0, now - start) / countTime;
    if (part >= 1) return;
    place.textContent = text.replace(amount, () => (value * (1 - (1 - part) ** 3)).toLocaleString("en-US", digits));
    requestAnimationFrame(step);
  };
  step(start);
});

// What a price is worth as a number: "$1,250.50" and "1.2M gp".
const worth = (text) => {
  const [, digits, , unit] = text.match(/(\d[\d,]*(\.\d+)?)\s*([KMB])?/) ?? [];
  return Number(digits?.replaceAll(",", "")) * ({ K: 1e3, M: 1e6, B: 1e9 }[unit] ?? 1);
};
// The asked price climbs as a level behind the item. It slows down where the known price is marked, then passes it or stops below.
const climb = async (panel, place, text, knownText, isHigher) => {
  const known = worth(knownText);
  const value = worth(text);
  if (isStill.matches || !(known > 0) || !(value > 0) || known === value || value > known !== isHigher) return countUp(place, text);
  const top = isHigher ? lineLevel + (0.94 - lineLevel) * (0.35 + 0.65 * (1 - known / value)) : 0.3 + (lineLevel - 0.34) * (value / known);
  const level = document.createElement("i");
  const line = document.createElement("i");
  level.className = "price-game__level";
  line.className = "price-game__line";
  line.textContent = knownText;
  panel.style.setProperty("--line", lineLevel);
  panel.prepend(level, line);
  const found = text.match(amount);
  const decimals = Math.max((found[1]?.length ?? 1) - 1, 0);
  const digits = { minimumFractionDigits: decimals, maximumFractionDigits: decimals };
  const near = Math.min(top, lineLevel) * 0.9;
  const heightAt = (part) => {
    if (part < 0.4) return near * (1 - (1 - part / 0.4) ** 2);
    if (!isHigher) return near + (top - near) * (1 - (1 - (part - 0.4) / 0.6) ** 2);
    if (part < 0.75) return near + (lineLevel - near) * ((part - 0.4) / 0.35);
    return lineLevel + (top - lineLevel) * (1 - (1 - (part - 0.75) / 0.25) ** 3);
  };
  const shareAt = (height) => (isHigher && height > lineLevel ? known / value + (1 - known / value) * ((height - lineLevel) / (top - lineLevel)) : (height / Math.min(top, lineLevel)) * Math.min(1, known / value));
  let nextTick = 0;
  await new Promise((done) => {
    const start = performance.now();
    // The timer ends the climb in a tab in the background too.
    const limit = setTimeout(done, climbTime + 200);
    const step = (now) => {
      const part = Math.min(1, Math.max(0, now - start) / climbTime);
      const height = heightAt(part);
      level.style.setProperty("--level", height);
      place.textContent = text.replace(amount, () => (Number(found[0].replaceAll(",", "")) * shareAt(height)).toLocaleString("en-US", digits));
      if (height > nextTick) {
        nextTick = height + 0.035;
        dispatchEvent(new CustomEvent("game-tick", { detail: height }));
      }
      if (part < 1) return requestAnimationFrame(step);
      clearTimeout(limit);
      done();
    };
    requestAnimationFrame(step);
  });
  level.style.setProperty("--level", top);
  place.textContent = text;
};

// A tap or a key goes on at once.
const look = async () => {
  const seen = new AbortController();
  await Promise.race([wait(isStill.matches ? 1500 : holdTime), new Promise((done) => {
    game.addEventListener("pointerdown", done, { signal: seen.signal });
    addEventListener("keydown", (event) => event.key !== "Tab" && done(), { signal: seen.signal });
  })]);
  seen.abort();
};

const answer = async (button) => {
  isBusy = true;
  const tappedAt = performance.now();
  const saysHigher = button === answers()[0];
  const address = addressOf(button);
  const isKeyboard = button.matches(":focus-visible");
  let page;
  try {
    page = await read(address);
  } catch {
    location.href = address;
    return;
  }
  const next = page.querySelector("#play");
  const track = game.querySelector(".price-game__track");
  const [known, asked] = track.children;
  const price = document.createElement("p");
  price.className = "price-game__price";
  price.classList.toggle("price-game__price--long", next.dataset.price.length > 11);
  asked.querySelector(".price-game__answer").replaceChildren(price);
  // The first button says higher.
  const isHigher = saysHigher === (next.dataset.outcome === "right");
  await climb(asked, price, next.dataset.price, known.querySelector(".price-game__price").textContent, isHigher);

  asked.classList.add("price-game__panel--" + next.dataset.outcome);
  const marks = next.querySelector(".price-game__marks");
  const newest = [...marks.querySelectorAll(".price-game__mark--right, .price-game__mark--wrong")].at(-1);
  newest.classList.add("price-game__mark--newest");
  game.querySelector(".price-game__marks").replaceWith(marks);
  dispatchEvent(new CustomEvent("game-answer", { detail: { isRight: next.dataset.outcome === "right", at: asked.querySelector(".price-game__picture"), tappedAt } }));
  document.querySelector("#play-status").textContent = `${newest.textContent} ${next.dataset.price}`;
  await look();

  const result = next.querySelector(".price-game__result");
  const arriving = result ?? next.querySelector(".price-game__panel:last-child");
  if (result) dispatchEvent(new CustomEvent("round-finished", { detail: result }));
  track.append(arriving);
  track.offsetWidth; // Places the new half before the movement starts.
  asked.classList.remove("price-game__panel--right", "price-game__panel--wrong");
  asked.querySelectorAll(".price-game__level, .price-game__line").forEach((part) => part.remove());
  track.classList.add("price-game__track--moving");
  track.classList.toggle("price-game__track--to-result", Boolean(result));
  if (!isStill.matches) await wait(slideTime);
  known.remove();
  if (result) asked.remove();
  track.className = "price-game__track";
  const bar = next.querySelector(".price-game__bar");
  newest.classList.remove("price-game__mark--newest");
  bar.append(marks);
  game.querySelector(".price-game__bar").replaceWith(bar);
  pages.clear();
  // On a page that only lends the game its place, the address stays.
  if (!game.closest("[data-game]")) history.replaceState(null, "", address);
  isBusy = false;
  if (!result) dispatchEvent(new Event("question-shown"));
  if (result) {
    const more = document.querySelector("#play-more");
    if (!more.childElementCount) more.replaceWith(page.querySelector("#play-more"));
    result.querySelector("h2").focus({ preventScroll: true });
    dispatchEvent(new Event("content-replaced"));
    return;
  }
  if (isKeyboard) answers()[0].focus();
  prepare();
};

document.addEventListener("submit", (event) => {
  if (!event.submitter?.matches(".price-game__choices button")) return;
  event.preventDefault();
  if (!isBusy) answer(event.submitter);
});
// The keys lie as the answers do. Up and down stay free for scrolling.
document.addEventListener("keydown", (event) => {
  const index = ["ArrowLeft", "ArrowRight"].indexOf(event.key);
  const isTyping = event.target.closest?.("input, select, textarea, [role=listbox]");
  if (index < 0 || isBusy || isTyping || event.repeat || event.altKey || event.ctrlKey || event.metaKey) return;
  const button = answers()[index];
  if (button) answer(button);
});
addEventListener("round-started", () => {
  pages.clear();
  prepare();
});
prepare();
