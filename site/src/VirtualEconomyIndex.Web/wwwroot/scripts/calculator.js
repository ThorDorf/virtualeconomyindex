/* size-budget-bytes: 3072 */
const calculatorsIn = (page) => [...page.querySelectorAll('form[data-enhance="calculator"]')];
// The results may stand anywhere on the page: an output outside the form names it in its form attribute.
const resultsOf = (form) => [...form.elements].filter((element) => element.localName === "output");

// Shows the messages of the response beside the fields. The inputs themselves stay, with what the visitor is typing.
const showFieldMessages = (form, nextForm) => {
  for (const field of form.querySelectorAll(".form-field [id][name]")) {
    const nextField = nextForm.querySelector(`#${CSS.escape(field.id)}`);
    if (!nextField) continue;
    for (const name of ["aria-invalid", "aria-describedby"]) {
      if (nextField.hasAttribute(name)) field.setAttribute(name, nextField.getAttribute(name));
      else field.removeAttribute(name);
    }
    const box = field.closest(".form-field");
    const nextBox = nextField.closest(".form-field");
    if (nextBox.dataset.state) box.dataset.state = nextBox.dataset.state;
    else delete box.dataset.state;
    box.querySelector(".form-field__error")?.remove();
    const message = nextBox.querySelector(".form-field__error");
    if (!message) continue;
    message.setAttribute("role", "alert");
    box.append(message);
  }
};

for (const form of calculatorsIn(document)) {
  const outputs = resultsOf(form);
  if (!outputs.length) continue;
  // The position of this form tells which form of the response belongs to it.
  const position = calculatorsIn(document).indexOf(form);
  let timer;
  let controller;

  const recalculate = async () => {
    controller?.abort();
    controller = new AbortController();
    const { signal } = controller;
    const address = new URL(form.action);
    address.search = new URLSearchParams(new FormData(form));
    address.hash = "";
    outputs.forEach((output) => output.setAttribute("aria-busy", "true"));
    try {
      const response = await fetch(address, { signal });
      if (!response.ok) throw new Error(String(response.status));
      const page = new DOMParser().parseFromString(await response.text(), "text/html");
      const nextForm = calculatorsIn(page)[position];
      const nextOutputs = nextForm ? resultsOf(nextForm) : [];
      if (nextOutputs.length !== outputs.length) throw new Error("no result");
      if (signal.aborted) return;
      showFieldMessages(form, nextForm);
      outputs.forEach((output) => output.removeAttribute("aria-busy"));
      // A page can keep the last answer while a field is wrong, so that it does not jump under the visitor who is typing.
      const hasAnswer = !outputs.some((output) => output.querySelector('[role="alert"]'));
      if ("keepAnswer" in form.dataset && hasAnswer && nextForm.querySelector('[aria-invalid="true"]')) return;
      outputs.forEach((output, index) => {
        output.replaceChildren(...nextOutputs[index].childNodes);
        output.dispatchEvent(new Event("calculator-answer", { bubbles: true }));
      });
      document.title = page.title;
      // The response address differs from the requested one when the server redirects to a shorter form.
      history.replaceState(history.state, "", response.url);
    } catch {
      if (!signal.aborted) form.submit();
    }
  };

  form.addEventListener("input", () => {
    clearTimeout(timer);
    timer = setTimeout(recalculate, 300);
  });
}
