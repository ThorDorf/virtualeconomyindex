/* size-budget-bytes: 1152 */
// The slider sets the number of pieces; every amount is that of one piece as often.
for (const section of document.querySelectorAll('[data-enhance="piece-reckoner"]')) {
  const slider = section.querySelector("input");
  if (!slider) continue;
  const count = section.querySelector("output");
  const amounts = [...section.querySelectorAll("[data-amount]")].map((place) => [place, place.textContent]);
  // 20999 copper is "2g 9s 99c", and from a hundred gold on only the gold is shown, as in the page itself.
  const coins = (copper) =>
    copper >= 1e6
      ? `${Math.round(copper / 1e4).toLocaleString("en-US")}g`
      : [[copper / 1e4, "g"], [(copper / 100) % 100, "s"], [copper % 100, "c"]].filter(([number]) => number >= 1).map(([number, metal]) => Math.floor(number) + metal).join(" ") || "0c";
  const print = ({ amount, prefix, suffix, digits, copper, sign }, pieces) => {
    const total = Math.abs(amount * pieces);
    const places = total < 1e4 ? Number(digits) : 0;
    const before = Number(amount) < 0 ? "\u2212" : sign === "gain" ? "+" : "";
    return before + (copper === "true" ? coins(Math.round(total)) : prefix + total.toLocaleString("en-US", { maximumFractionDigits: places, minimumFractionDigits: suffix || prefix ? places : 0 }) + suffix);
  };
  slider.addEventListener("input", () => {
    const pieces = Number(slider.value);
    count.textContent = pieces === 1 ? count.dataset.one : count.dataset.many.replace("{0}", pieces.toLocaleString("en-US"));
    slider.setAttribute("aria-valuetext", count.textContent);
    for (const [place, one] of amounts) place.textContent = pieces === 1 ? one : print(place.dataset, pieces);
  });
  slider.parentElement.hidden = false;
}
