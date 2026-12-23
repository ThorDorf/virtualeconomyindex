/* size-budget-bytes: 1024 */
// The price of an alert is the same thing in three places: the field, the level on the graph and the suggestions. Changing one
// moves the others. Without this script the suggestions are links and the field works by itself.
const input = document.querySelector(".price-ask input");
const graph = document.querySelector("[data-alert-graph]");
const suggestions = document.querySelectorAll("[data-price]");

// The same separator twice, as in 1,250,000, separates thousands.
const read = (text) => Number(/([.,]).*\1/.test(text) ? text.replace(/[.,]/g, "") : text.replace(",", "."));

const show = () => {
  input.size = Math.min(14, Math.max(3, input.value.length));
  const price = read(input.value);
  for (const link of suggestions) link.toggleAttribute("aria-current", price === read(link.dataset.price));
  if (!graph || !price) return;
  const { low, high } = graph.dataset;
  const position = `${Math.min(97, Math.max(3, ((high - price) / (high - low)) * 100))}%`;
  for (const part of graph.querySelectorAll("[data-level]")) {
    for (const name of ["y", "y1", "y2"]) if (part.hasAttribute(name)) part.setAttribute(name, position);
  }
};
const set = (price) => {
  input.value = price;
  show();
};

input.addEventListener("input", show);
for (const link of suggestions) {
  link.addEventListener("click", (event) => {
    event.preventDefault();
    set(link.dataset.price);
  });
}

const drag = ({ clientY }) => {
  const { top, height } = graph.getBoundingClientRect();
  const { low, high } = graph.dataset;
  const price = high - Math.min(1, Math.max(0, (clientY - top) / height)) * (high - low);
  set(price < 1e6 ? Number(price.toFixed(price < 1 ? 3 : price < 1000 ? 2 : 0)) : Number(price.toPrecision(4)).toLocaleString("en-US"));
};
const grip = graph?.querySelector(".alert-graph__grip");
grip?.addEventListener("pointerdown", (event) => {
  event.preventDefault();
  grip.setPointerCapture(event.pointerId);
});
grip?.addEventListener("pointermove", (event) => grip.hasPointerCapture(event.pointerId) && drag(event));
graph?.addEventListener("click", drag);
