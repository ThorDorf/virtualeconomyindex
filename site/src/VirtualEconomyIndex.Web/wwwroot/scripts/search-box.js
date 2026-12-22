/* size-budget-bytes: 384 */
const inputs = [...document.querySelectorAll('[data-enhance="search-suggestions"] input')];
const load = () => import(inputs[0].form.dataset.script);
for (const input of inputs) input.addEventListener("focus", load, { once: true });
addEventListener("keydown", (event) => {
  if (event.ctrlKey || event.metaKey ? event.key !== "k" : event.key !== "/" || event.target.closest("input,select,textarea")) return;
  const input = inputs.find((input) => input.checkVisibility());
  if (!input) return;
  event.preventDefault();
  input.focus();
});
if (inputs.includes(document.activeElement)) load();
