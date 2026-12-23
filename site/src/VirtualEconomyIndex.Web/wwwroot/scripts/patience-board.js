/* size-budget-bytes: 640 */
// A row is a button that changes the sentence and the two prices.
for (const section of document.querySelectorAll('[data-enhance="patience-board"]')) {
  const answer = section.firstElementChild;
  const rows = [...section.querySelectorAll("li")];
  for (const row of rows) {
    const button = row.querySelector("button");
    button.addEventListener("click", () => {
      for (const other of rows) {
        other.dataset.chosen = other === row;
        other.querySelector("button").setAttribute("aria-pressed", other === row);
      }
      for (const name of ["saving", "now", "order"]) {
        answer.querySelector(`[data-${name}]`).textContent = row.dataset[name];
      }
      const link = answer.querySelector("[data-name]");
      link.textContent = button.textContent;
      link.href = row.querySelector("a").href;
    });
    button.hidden = false;
  }
  section.dataset.ready = "";
}
