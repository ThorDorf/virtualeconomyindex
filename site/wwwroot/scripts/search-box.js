/* size-budget-bytes: 384 */
const inputs = [...document.querySelectorAll('[data-enhance="search-suggestions"] input')];
const load = () => import(inputs[0].form.dataset.script);
for (const input of inputs) input.addEventListener("focus", load, { once: true });
addEventListener("keydown", (event) => {
  if (event.ctrlKey || event.metaKey ? event.key !== "k" : event.key !== "/" || event.target.closest("input,select,textarea")) return;
  event.preventDefault();
  const input = inputs.find((input) => input.checkVisibility());
  if (input) input.focus();
  else document.querySelector(".header-search").open = true;
});
if (inputs.includes(document.activeElement)) load();
