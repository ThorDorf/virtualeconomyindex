/* size-budget-bytes: 2048 */
// This or that and One price is a lie without a new page. The answer is in the page, so a tap shows it at once; the vote is
// sent and the next question fetched behind it. A failed request opens the next page itself.
const holdTime = 1700;
const raceTime = 1200;
const leaveTime = 260;
// When the prices of a trade show one after the other, and when its outcome does: as in trade-offer.css.
const tradeTicks = [0, 140, 280, 480];
const tradeTime = 800;
const smallestShare = 0.36;
const isStill = matchMedia("(prefers-reduced-motion: reduce)");
const wait = (time) => new Promise((done) => setTimeout(done, time));
const game = document.querySelector("#play");
let isBusy = false;

const read = async (address) => {
  const response = await fetch(address, { headers: { "X-Question-Shown": "1" } });
  const page = new DOMParser().parseFromString(await response.text(), "text/html");
  const next = page.querySelector("#play");
  if (!response.ok || !next) throw new Error(address);
  await Promise.race([wait(3000), Promise.allSettled([...next.querySelectorAll("image")].map((picture) => {
    const ahead = new Image();
    ahead.src = picture.getAttribute("href");
    return ahead.decode();
  }))]);
  return next;
};
const tick = (part) => dispatchEvent(new CustomEvent("game-tick", { detail: part }));
// Both sales start together and grow at the same speed, and the halves with them, until the first has to stop.
const race = (halves, sold) =>
  new Promise((done) => {
    const places = halves.map((half) => half.querySelector("[data-count]"));
    const most = Math.max(...sold);
    const start = performance.now();
    let nextTick = 0;
    const show = (part) => {
      const reached = sold.map((total) => Math.min(total, most * part ** 1.6));
      const share = part ? reached[0] / (reached[0] + reached[1]) : 0.5;
      const kept = Math.min(1 - smallestShare, Math.max(smallestShare, share));
      halves.forEach((half, index) => {
        half.style.setProperty("--share", index ? 1 - kept : kept);
        half.classList.toggle("this-or-that__panel--stopped", reached[index] === sold[index] && part < 1);
        places[index].textContent = Math.round(reached[index]).toLocaleString("en-US");
      });
    };
    const step = (now) => {
      const part = isStill.matches ? 1 : Math.min(1, Math.max(0, now - start) / raceTime);
      show(part);
      if (part >= nextTick) {
        nextTick = part + 0.05;
        tick(part);
      }
      if (part < 1) requestAnimationFrame(step);
      else done();
    };
    step(start);
  });
// A tap or a key goes on at once, but not the second half of a double tap.
const look = async () => {
  await wait(600);
  const seen = new AbortController();
  await Promise.race([wait(holdTime - 600), new Promise((done) => {
    game.addEventListener("pointerdown", done, { signal: seen.signal });
    addEventListener("keydown", (event) => event.key !== "Tab" && done(), { signal: seen.signal });
  })]);
  seen.abort();
  // The rest of this tap must not answer the next question.
  await wait(60);
};

const answer = async (button) => {
  isBusy = true;
  const tappedAt = performance.now();
  const isKeyboard = button.matches(":focus-visible");
  const form = button.form;
  const address = new URL(form.action);
  fetch(address, { method: "POST", body: new URLSearchParams({ [button.name]: button.value }), redirect: "manual", keepalive: true }).catch(() => {});
  address.searchParams.set("answers", (address.searchParams.get("answers") ?? "") + button.value);
  const next = read(address).catch(() => null);

  button.classList.add("this-or-that__panel--yours");
  form.classList.add("this-or-that__pair--taken");
  const halves = [...form.querySelectorAll("[data-sold]")];
  if (halves.length) {
    form.classList.add("this-or-that__pair--racing");
    await race(halves, halves.map((half) => Number(half.dataset.sold)));
    form.classList.remove("this-or-that__pair--racing");
  } else if ("purse" in button.dataset && !isStill.matches) {
    tradeTicks.forEach((time, index) => setTimeout(tick, time, index / tradeTicks.length));
    await wait(tradeTime);
  }
  const isRight = form.dataset.right === button.value;
  game.querySelector(".price-game__mark--now")?.classList.replace("price-game__mark--now", `price-game__mark--${isRight ? "right" : "wrong"}`);
  // The sparks fly where the answer stands: at the outcome of a trade, else at the picture that was tapped.
  const at = button.querySelector(".price-game__picture") ?? button.nextElementSibling;
  dispatchEvent(new CustomEvent("game-answer", { detail: { isRight, at, tappedAt, purse: button.dataset.purse } }));
  document.querySelector("#play-status").textContent = form.dataset.answer;
  await look();

  const arriving = await next;
  if (!arriving) {
    location.href = address;
    return;
  }
  if (!isStill.matches) {
    form.classList.add("this-or-that__pair--leaving");
    form.dataset.choice = button.value;
    await wait(leaveTime);
  }
  game.replaceChildren(...arriving.children);
  history.replaceState(null, "", address);
  isBusy = false;
  const heading = game.querySelector(".price-game__score h2");
  if (heading) {
    dispatchEvent(new CustomEvent("round-finished", { detail: heading.closest(".price-game__result") }));
    heading.focus({ preventScroll: true });
    dispatchEvent(new Event("content-replaced"));
  } else {
    dispatchEvent(new Event("question-shown"));
    if (isKeyboard) game.querySelector("form button").focus();
  }
};

document.addEventListener("submit", (event) => {
  if (!event.target.matches("#play form[method=post]")) return;
  event.preventDefault();
  if (!isBusy && event.submitter) answer(event.submitter);
});
// The arrows lie as two halves do on a wide screen, more items have numbers. Up and down stay free for scrolling.
document.addEventListener("keydown", (event) => {
  const buttons = game.querySelectorAll("form[method=post] button:enabled");
  const index = (buttons.length > 2 ? ["1", "2", "3", "4"] : ["ArrowLeft", "ArrowRight"]).indexOf(event.key);
  const isTyping = event.target.closest?.("input, select, textarea, [role=listbox]");
  if (index < 0 || isBusy || isTyping || event.repeat || event.altKey || event.ctrlKey || event.metaKey) return;
  const button = buttons[index];
  if (button) answer(button);
});
