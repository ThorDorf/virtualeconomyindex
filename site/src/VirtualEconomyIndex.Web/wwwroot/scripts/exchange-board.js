/* size-budget-bytes: 1024 */
// A tap on a heading sorts the board. Once in view, the prices turn over from the day before.
const still = matchMedia("(prefers-reduced-motion: reduce)").matches;
for (const board of document.querySelectorAll('[data-enhance="exchange-board"]')) {
  const body = board.querySelector("tbody");
  const rows = [...body.rows];

  for (const heading of board.querySelectorAll("th[data-sort]")) {
    const button = document.createElement("button");
    button.type = "button";
    button.append(...heading.childNodes);
    heading.append(button);
    button.addEventListener("click", () => {
      const sign = heading.ariaSort === "descending" ? 1 : -1;
      for (const other of board.querySelectorAll("[aria-sort]")) other.removeAttribute("aria-sort");
      heading.ariaSort = sign < 0 ? "descending" : "ascending";
      const value = (row) => Number(row.cells[heading.cellIndex].dataset.value ?? -sign * Infinity);
      delete board.dataset.board;
      const before = rows.map((row) => row.offsetTop);
      body.append(...rows.toSorted((first, second) => sign * (value(first) - value(second)) || 0));
      if (still) return;
      rows.forEach((row, index) => row.animate(
        [{ transform: `translateY(${before[index] - row.offsetTop}px)` }, { transform: "none" }],
        { duration: 450, easing: "cubic-bezier(0.2, 0, 0, 1)" },
      ));
    });
  }

  rows.forEach((row, index) => row.style.setProperty("--turn-delay", `${Math.min(index, 12) * 90}ms`));
  board.dataset.board = "waiting";
  new IntersectionObserver((entries, observer) => {
    if (!entries.some((entry) => entry.isIntersecting)) return;
    observer.disconnect();
    board.dataset.board = "turning";
  }, { rootMargin: "0px 0px -30% 0px" }).observe(body.rows[0]);
}
