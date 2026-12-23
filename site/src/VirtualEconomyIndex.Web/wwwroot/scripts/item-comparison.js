/* size-budget-bytes: 1536 */
// Choosing a picture swaps the comparison without loading the page; moving over the graph shows both changes up to that day.
for (const section of document.querySelectorAll('[data-enhance="item-comparison"]')) {
  let latest;

  section.addEventListener("click", async (event) => {
    const link = event.target.closest(".item-comparison__choices a");
    if (!link || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    event.preventDefault();
    if (link.hasAttribute("aria-current")) return;
    latest = link;
    section.querySelector(".item-comparison__choices [aria-current]")?.removeAttribute("aria-current");
    link.setAttribute("aria-current", "true");
    section.setAttribute("aria-busy", "true");
    try {
      const response = await fetch(link.href);
      if (!response.ok) throw new Error(link.href);
      const page = new DOMParser().parseFromString(await response.text(), "text/html");
      if (latest !== link) return;
      // The pictures stay, so nothing moves under the finger; the ranges and versions above keep the comparison.
      for (const part of [".item-comparison__answer", ".item-comparison__chart", ".item-stage__actions .choice-control", ".item-stage__variants"]) {
        document.querySelector(part)?.replaceChildren(...page.querySelector(part).childNodes);
      }
      section.removeAttribute("aria-busy");
      history.replaceState(null, "", link.href);
    } catch {
      if (latest === link) location.href = link.href;
    }
  });

  const read = (event) => {
    const frame = section.querySelector(".comparison-chart__frame");
    // A finger that lets go leaves its day standing.
    if (!frame || (event.type === "pointerleave" && event.pointerType === "touch")) return;
    const isReading = event.type !== "pointerleave" && frame.contains(event.target);
    if (!isReading && !frame.hasAttribute("data-reading")) return;
    frame.toggleAttribute("data-reading", isReading);
    const box = frame.getBoundingClientRect();
    const share = Math.max(0, Math.min(1, (event.clientX - box.left) / box.width));
    const swap = (element, text) => {
      element.dataset.rest ??= element.textContent;
      element.textContent = isReading ? text : element.dataset.rest;
    };
    let day;
    for (const number of section.querySelectorAll("[data-values]")) {
      const values = number.dataset.values.split(" ");
      day = Math.round(share * (values.length - 1));
      const value = Number(values[day]);
      swap(number, (value > 0 ? "+" : value < 0 ? "\u2212" : "") + Math.abs(value).toFixed(1) + "%");
      const rule = frame.querySelector(".comparison-chart__rule");
      for (const end of ["x1", "x2"]) rule.setAttribute(end, (day / (values.length - 1)) * 100 + "%");
    }
    const firstDay = Date.parse(section.querySelector(".comparison-chart").dataset.firstDay);
    swap(section.querySelector("[data-period]"), new Date(firstDay + day * 864e5).toLocaleDateString("en-GB", { day: "numeric", month: "long", timeZone: "UTC" }));
  };
  for (const type of ["pointerdown", "pointermove", "pointerleave"]) section.addEventListener(type, read);
}
