/* size-budget-bytes: 1024 */
// A ticked part goes quiet in the ring, the number in the middle is what is left, and one line says what to buy.
for (const section of document.querySelectorAll('[data-enhance="set-ring"]')) {
  const boxes = [...section.querySelectorAll("input")];
  const pieces = section.querySelectorAll("circle");
  const number = section.querySelector(".set-ring__number");
  const comparison = section.querySelector("[role=status]");
  const { setPrice, partsCheaper, setCheaper, same, complete } = section.dataset;
  const allParts = comparison.textContent;
  const print = (value) => Math.round(value).toLocaleString("en-US");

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
    number.textContent = print(left);
  };
  boxes.forEach((box) => { box.disabled = false; });
  section.addEventListener("change", update);
}
