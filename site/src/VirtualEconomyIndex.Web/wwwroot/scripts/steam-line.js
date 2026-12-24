/* size-budget-bytes: 1664 */
// The place in the line, kept up to date. A longer wait is spent with a round of Higher or lower on the same page, and the
// picture comes by itself. Links of the game open beside this page, so that nobody loses the place.
const line = document.querySelector('[data-enhance="steam-line"]');
const { placeUrl, resultUrl, askSeconds, gameFromSeconds, gameUrl, ownFromSeconds, next, nth, soon, minute, minutes } = line.dataset;
const stage = document.querySelector("[data-game]");
let isGameAsked = false;

const showGame = async () => {
  const page = new DOMParser().parseFromString(await (await fetch(gameUrl)).text(), "text/html");
  const parts = ["#play-status", "#play", "#play-more"].map((name) => page.querySelector(name));
  const script = page.querySelector('script[src*="price-game"]');
  if (parts.includes(null) || !script) return;
  const sheet = document.createElement("link");
  sheet.rel = "stylesheet";
  sheet.href = page.querySelector('link[href*="price-game"]').getAttribute("href");
  await new Promise((done) => {
    sheet.onload = done;
    document.head.append(sheet);
  });
  stage.append(...parts);
  stage.addEventListener("click", (event) => {
    const link = event.target.closest("a");
    if (link) link.target = "_blank";
  }, true);
  stage.hidden = false;
  await import(script.getAttribute("src"));
};

const ask = async () => {
  let pause = Number(askSeconds);
  try {
    const { isReady, place, seconds, isKnown } = await (await fetch(placeUrl, { cache: "no-store" })).json();
    if (isReady) {
      location.replace(resultUrl);
      return;
    }
    line.querySelector("[data-place]").textContent = place === 1 ? next : nth.replace("{0}", place);
    line.querySelector("[data-wait]").textContent = seconds < 45 ? soon : seconds < 90 ? minute : minutes.replace("{0}", Math.ceil(seconds / 60));
    line.querySelector("[data-own]").hidden = !isKnown || seconds < Number(ownFromSeconds);
    if (seconds < Number(gameFromSeconds)) {
      pause = 1;
    } else if (!isGameAsked) {
      isGameAsked = true;
      showGame().catch(() => {});
    }
  } catch {
    // The next question may get through.
  }
  setTimeout(ask, pause * 1000);
};
ask();
