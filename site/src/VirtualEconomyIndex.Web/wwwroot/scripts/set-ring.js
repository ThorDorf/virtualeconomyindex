/* size-budget-bytes: 1024 */
// A ticked part goes quiet in the ring, the number in the middle counts to what is left, and one line says what to buy.
const duration = 500;
const still = matchMedia("(prefers-reduced-motion: reduce)");
for (const section of document.querySelectorAll('[data-enhance="set-ring"]')) {
  const boxes = [...section.querySelectorAll("input")];
  const pieces = section.querySelectorAll("circle");
  const number = section.querySelector(".set-ring__number");
  const comparison = section.querySelector("[role=status]");
  const { setPrice, partsCheaper, setCheaper, same, complete } = section.dataset;
  const allParts = comparison.textContent;
  const print = (value) => Math.round(value).toLocaleString("en-US");
  const total = boxes.reduce((sum, box) => sum + Number(box.value), 0);
  let shown = total;
  let run = 0;

  const count = (to) => {
    const from = shown;
    const current = ++run;
    let start;
    const step = (now) => {
      if (current !== run) return;
      start ??= now;
      const time = still.matches ? 1 : Math.min((now - start) / duration, 1);
      shown = from + (to - from) * (1 - (1 - time) ** 3);
      number.textContent = print(shown);
      if (time < 1) requestAnimationFrame(step);
    };
    requestAnimationFrame(step);
  };

  const update = () => {
    let left = 0;
    boxes.forEach((box, index) => {
      pieces[index].toggleAttribute("data-owned", box.checked);
      if (!box.checked) left += Number(box.value);
    });
    const missing = boxes.filter((box) => !box.checked).length;
    const difference = left - Number(setPrice);
    comparison.textContent =
      missing === boxes.length || (missing && !setPrice) ? allParts
      : !missing ? complete
      : (difference < 0 ? partsCheaper : difference > 0 ? setCheaper : same).replace("{0}", print(Math.abs(difference)));
    count(left);
  };
  boxes.forEach((box) => { box.disabled = false; });
  section.addEventListener("change", update);
}
