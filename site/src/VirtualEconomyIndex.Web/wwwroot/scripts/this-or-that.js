/* size-budget-bytes: 1024 */
// This or that and One price is a lie without a new page. The answer is in the page, so a tap shows it at once; the vote is
// sent and the next question fetched behind it. A failed request opens the next page itself.
const holdTime = 2600;
const countTime = 650;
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
const countUp = (place, total) => {
  const start = performance.now();
  const step = (now) => {
    const part = isStill.matches ? 1 : Math.min(1, Math.max(0, now - start) / countTime);
    place.textContent = Math.round(total * (1 - (1 - part) ** 3)).toLocaleString("en-US");
    if (part < 1) requestAnimationFrame(step);
  };
  step(start);
};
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
  const isKeyboard = button.matches(":focus-visible");
  const form = button.form;
  const address = new URL(form.action);
  fetch(address, { method: "POST", body: new URLSearchParams({ [button.name]: button.value }), redirect: "manual", keepalive: true }).catch(() => {});
  address.searchParams.set("answers", (address.searchParams.get("answers") ?? "") + button.value);
  const next = read(address).catch(() => null);

  // Only This or that has sales to count up to.
  const halves = [...form.querySelectorAll("[data-sold]")];
  const sold = halves.map((half) => Number(half.dataset.sold));
  const share = Math.min(1 - smallestShare, Math.max(smallestShare, sold[0] / (sold[0] + sold[1])));
  halves.forEach((half, index) => {
    half.style.setProperty("--share", index ? 1 - share : share);
    countUp(half.querySelector("[data-count]"), sold[index]);
  });
  button.classList.add("this-or-that__panel--yours");
  form.classList.add("this-or-that__pair--taken");
  const isRight = form.dataset.right === button.value;
  game.querySelector(".price-game__mark--now")?.classList.replace("price-game__mark--now", `price-game__mark--${isRight ? "right" : "wrong"}`);
  const purse = game.querySelector("p[data-purse]");
  if (purse) purse.textContent = button.dataset.purse;
  document.querySelector("#play-status").textContent = form.dataset.answer;
  await look();

  const arriving = await next;
  if (!arriving) {
    location.href = address;
    return;
  }
  game.replaceChildren(...arriving.children);
  history.replaceState(null, "", address);
  isBusy = false;
  const heading = game.querySelector(".price-game__score h2");
  if (heading) {
    dispatchEvent(new CustomEvent("round-finished", { detail: heading.closest(".price-game__result") }));
    heading.focus({ preventScroll: true });
    dispatchEvent(new Event("content-replaced"));
  } else if (isKeyboard) {
    game.querySelector("form button").focus();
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
