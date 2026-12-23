/* size-budget-bytes: 1280 */
// A rung is a button: the two chosen last are compared. With a mouse a chosen rung can also be dragged along the ladder.
for (const section of document.querySelectorAll('[data-enhance="currency-ladder"]')) {
  const rungs = [...section.querySelectorAll("li")];
  const text = (name) => section.querySelector(`[data-${name}]`);
  const name = (place, rung, form) => {
    const link = text(place);
    const page = rung.querySelector("a");
    link.textContent = rung.dataset[form];
    // The currency the prices are in has no page.
    page ? link.setAttribute("href", page.getAttribute("href")) : link.removeAttribute("href");
  };
  let chosen = rungs.filter((rung) => rung.dataset.chosen === "true");
  let dragged = null;

  const show = () => {
    const [upper, lower] = chosen.map((rung) => rungs.indexOf(rung)).sort((one, other) => one - other);
    rungs.forEach((rung, index) => {
      const isChosen = index === upper || index === lower;
      rung.dataset.chosen = isChosen;
      rung.dataset.between = index > upper && index <= lower;
      rung.firstElementChild.setAttribute("aria-pressed", isChosen);
    });
    const ratio = rungs[upper].dataset.price / rungs[lower].dataset.price;
    const amount = ratio.toLocaleString("en-US", { maximumFractionDigits: ratio >= 100 ? 0 : ratio >= 10 ? 1 : 2 });
    text("amount").textContent = amount;
    name("upper", rungs[upper], "name");
    name("lower", rungs[lower], amount === "1" ? "name" : "plural");
  };
  const choose = (rung) => {
    if (!chosen.includes(rung)) {
      chosen = [chosen[1], rung];
      show();
    }
  };

  section.addEventListener("click", (event) => event.target.closest("button") && choose(event.target.closest("li")));
  section.addEventListener("pointerdown", (event) => {
    const rung = event.target.closest("li");
    dragged = event.pointerType === "mouse" && chosen.includes(rung) ? rung : null;
    if (dragged === chosen[0]) {
      chosen.reverse();
    }
  });
  section.addEventListener("pointerover", (event) => {
    const rung = event.target.closest("li");
    if (dragged && rung && event.buttons === 1 && !chosen.includes(rung)) {
      chosen[1] = dragged = rung;
      show();
    }
  });

  rungs.forEach((rung) => { rung.firstElementChild.hidden = false; });
  text("hint").hidden = false;
  section.dataset.ready = "";
}
