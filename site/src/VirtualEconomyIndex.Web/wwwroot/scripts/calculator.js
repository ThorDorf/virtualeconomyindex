/* size-budget-bytes: 3072 */
for (const form of document.querySelectorAll('form[data-enhance="calculator"]')) {
  const output = form.querySelector("output.calculator__results");
  if (!output) continue;
  // The position of this form tells which result of the response belongs to it.
  const position = [...document.querySelectorAll('form[data-enhance="calculator"]')].indexOf(form);
  let timer;
  let controller;

  const recalculate = async () => {
    controller?.abort();
    controller = new AbortController();
    const { signal } = controller;
    const address = new URL(form.action);
    address.search = new URLSearchParams(new FormData(form));
    address.hash = "";
    output.setAttribute("aria-busy", "true");
    try {
      const response = await fetch(address, { signal });
      if (!response.ok) throw new Error(String(response.status));
      const page = new DOMParser().parseFromString(await response.text(), "text/html");
      const next = page.querySelectorAll('form[data-enhance="calculator"] output.calculator__results')[position];
      if (!next) throw new Error("no result");
      if (signal.aborted) return;
      output.replaceChildren(...next.childNodes);
      // The response address differs from the requested one when the server redirects to a shorter form.
      history.replaceState(history.state, "", response.url);
      output.removeAttribute("aria-busy");
    } catch {
      if (!signal.aborted) form.submit();
    }
  };

  form.addEventListener("input", () => {
    clearTimeout(timer);
    timer = setTimeout(recalculate, 300);
  });
}
