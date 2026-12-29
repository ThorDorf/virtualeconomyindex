/* size-budget-bytes: 2048 */
// "Trade up": one of the results comes out, as often as its chance says, and the money of all tries is added up.
let tries = 0;
let total = 0;
let contract = "";

const money = (cents) => (cents < 0 ? "−" : "+") + "$" + (Math.abs(cents) / 100).toLocaleString("en-US", { minimumFractionDigits: 2 });
const centsOf = (text) => (/^[−-]/.test(text) ? -1 : 1) * Math.round(100 * Number(text.replace(/[^\d.]/g, "")));

const ready = () => {
  const button = document.querySelector("[data-trade-up]");
  if (button) button.hidden = false;
  // Another contract starts again.
  const now = document.querySelector("#trade-up-actions")?.dataset.contract;
  if (now === contract) return;
  [contract, tries, total] = [now, 0, 0];
  document.querySelector(".trade-up__luck").replaceChildren();
  document.querySelectorAll(".tool-results > li").forEach((result) => result.removeAttribute("data-won"));
};

document.addEventListener("click", (event) => {
  const button = event.target.closest("[data-trade-up]");
  if (!button) return;
  const results = [...document.querySelectorAll(".tool-results > li")];
  let left = Math.random() * results.reduce((sum, result) => sum + Number(result.dataset.chance), 0);
  const won = results.find((result) => (left -= Number(result.dataset.chance)) <= 0) ?? results.at(-1);
  results.forEach((result) => result.toggleAttribute("data-won", result === won));

  const place = document.querySelector(".trade-up__luck");
  const picture = won.querySelector(".tool-result__image").cloneNode(true);
  const words = document.createElement("p");
  const name = document.createElement("span");
  name.textContent = button.dataset.textResult.replace("{0}", won.querySelector(".tool-result__name").textContent.trim());
  words.append(name);
  if (won.dataset.gain) {
    const cents = centsOf(won.dataset.gain);
    tries += 1;
    total += cents;
    const gain = document.createElement("strong");
    gain.className = cents < 0 ? "tool__value--loss" : "tool__value--gain";
    gain.textContent = won.dataset.gain;
    const sum = document.createElement("span");
    sum.textContent = button.dataset[tries === 1 ? "textTotalOne" : "textTotal"].replace("{0}", tries).replace("{1}", money(total));
    words.append(gain, sum);
  }
  place.replaceChildren(picture, words);
});

document.addEventListener("calculator-changed", ready);
ready();
