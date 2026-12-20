/* size-budget-bytes: 2048 */
// Focuses the server-rendered error summary and, when a field loses focus, shows the same kind of message the server
// would, using the Constraint Validation state and the texts the server wrote into data-error-required and
// data-error-format. Submission is never intercepted: the server decides.
const summary = document.querySelector('[data-enhance="form-error-summary"]');
if (summary) summary.focus();

const problem = (input) => {
  if (input.validity.valueMissing) return input.dataset.errorRequired;
  const value = input.value.trim();
  if (!value) return null;
  if (input.validity.typeMismatch) return input.dataset.errorFormat;
  if (input.inputMode === "decimal" && Number.isNaN(Number(value.replace(",", ".")))) return input.dataset.errorFormat;
  return null;
};

const describe = (input, ids) => {
  if (ids.length) input.setAttribute("aria-describedby", ids.join(" "));
  else input.removeAttribute("aria-describedby");
};

const icon = () => {
  const namespace = "http://www.w3.org/2000/svg";
  const svg = document.createElementNS(namespace, "svg");
  svg.setAttribute("class", "icon icon--16");
  svg.setAttribute("width", "16");
  svg.setAttribute("height", "16");
  svg.setAttribute("aria-hidden", "true");
  const use = document.createElementNS(namespace, "use");
  use.setAttribute("href", "/images/icons.svg#alert-circle");
  svg.append(use);
  return svg;
};

const show = (input) => {
  const field = input.closest('[data-enhance="form-validation"]');
  if (!field || !("errorRequired" in input.dataset || "errorFormat" in input.dataset)) return;
  const message = problem(input);
  const errorId = `${input.id}-error`;
  const ids = (input.getAttribute("aria-describedby") || "").split(" ").filter((id) => id && id !== errorId);
  let paragraph = field.querySelector(".form-field__error");
  if (message) {
    if (!paragraph) {
      paragraph = document.createElement("p");
      paragraph.className = "form-field__error";
      paragraph.id = errorId;
      field.append(paragraph);
    }
    paragraph.replaceChildren(paragraph.querySelector("svg") || icon(), ` ${message}`);
    field.dataset.state = "error";
    input.setAttribute("aria-invalid", "true");
    describe(input, [...ids, errorId]);
  } else if (paragraph && paragraph.dataset.client !== undefined) {
    paragraph.remove();
    delete field.dataset.state;
    input.removeAttribute("aria-invalid");
    describe(input, ids);
  }
  if (paragraph && message) paragraph.dataset.client = "";
};

document.addEventListener("focusout", ({ target }) => {
  if (target.matches && target.matches(".form-field__input")) show(target);
});
