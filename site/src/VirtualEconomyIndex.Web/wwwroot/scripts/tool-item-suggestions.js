/* size-budget-bytes: 1536 */
for (const input of document.querySelectorAll('[data-enhance="tool-item-suggestions"]')) {
  const list = document.getElementById(input.getAttribute("list"));
  const url = input.dataset.suggestionsUrl;
  if (!list || !url) continue;
  let timer;
  let latest = 0;
  input.addEventListener("input", () => {
    clearTimeout(timer);
    const text = input.value.trim();
    if (text.length < 2) return;
    timer = setTimeout(async () => {
      const ticket = ++latest;
      try {
        const query = new URLSearchParams({ q: text, kind: input.dataset.kind || "items" });
        const response = await fetch(url + "?" + query);
        if (!response.ok || ticket !== latest) return;
        const entries = await response.json();
        list.replaceChildren(...entries.map((entry) => {
          const option = document.createElement("option");
          option.value = entry[input.dataset.fill || "slug"];
          option.label = entry.name;
          return option;
        }));
      } catch {}
    }, 250);
  });
}
