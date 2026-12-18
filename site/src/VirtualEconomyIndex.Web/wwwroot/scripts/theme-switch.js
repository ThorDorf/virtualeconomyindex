/* size-budget-bytes: 512 */
const root = document.documentElement;
const save = (name, value) => {
  document.cookie = `${name}=${value};max-age=${value ? 31536000 : 0};path=/;samesite=lax`;
};
const show = () => {
  for (const block of document.querySelectorAll('[data-enhance="theme-switch"]')) {
    for (const choice of block.querySelectorAll("[data-theme-choice]")) {
      choice.setAttribute("aria-pressed", choice.dataset.themeChoice === root.dataset.theme);
    }
    block.querySelector('[data-enhance="change-palette"]').checked = "changePalette" in root.dataset;
    block.dataset.ready = "";
  }
};
document.addEventListener("click", ({ target }) => {
  const choice = target.closest("[data-theme-choice]");
  if (!choice) return;
  save("theme", (root.dataset.theme = choice.dataset.themeChoice));
  show();
});
document.addEventListener("change", ({ target }) => {
  if (target.dataset.enhance !== "change-palette") return;
  if (target.checked) root.dataset.changePalette = "blue-orange";
  else delete root.dataset.changePalette;
  save("change-palette", target.checked ? "blue-orange" : "");
});
show();
