/* size-budget-bytes: 4096 */
// Upgrades the search box to a combobox with a list of suggestions. The focus never leaves the input; the form still
// submits to the search page when no suggestion is chosen or a request fails.
const debounceMilliseconds = 150;
const minimumLength = 2;

const create = (tag, className, text) => {
  const element = document.createElement(tag);
  element.className = className;
  if (text) element.textContent = text;
  return element;
};

const enhance = (form) => {
  const input = form.querySelector('input[type="search"]');
  const loading = form.querySelector("template");
  const identifier = `${input.id}-suggestions`;
  const panel = create("div", "search-suggestions");
  const message = create("p", "search-suggestions__message");
  // Screen readers announce a change only in an element that was there before, so the message is repeated outside the panel.
  const status = create("p", "visually-hidden");
  const list = create("div", "search-suggestions__list");
  const answers = new Map();
  let options = [];
  let active = -1;
  let timer;
  let controller;

  panel.hidden = true;
  panel.toggleAttribute("data-in-header", Boolean(form.closest("header")));
  message.setAttribute("aria-hidden", "true");
  status.setAttribute("role", "status");
  list.id = identifier;
  list.setAttribute("role", "listbox");
  list.setAttribute("aria-label", form.dataset.listLabel);
  panel.append(message, list);
  form.append(status, panel);
  input.setAttribute("role", "combobox");
  input.setAttribute("aria-autocomplete", "list");
  input.setAttribute("aria-controls", identifier);
  input.setAttribute("aria-expanded", "false");

  const activate = (index) => {
    options[active]?.setAttribute("aria-selected", "false");
    active = index;
    const option = options[active];
    if (option) {
      option.setAttribute("aria-selected", "true");
      option.scrollIntoView({ block: "nearest" });
      input.setAttribute("aria-activedescendant", option.id);
    } else {
      input.removeAttribute("aria-activedescendant");
    }
  };

  const show = (text, ...content) => {
    activate(-1);
    options = [];
    message.textContent = status.textContent = text;
    list.replaceChildren(...content);
    panel.hidden = false;
    input.setAttribute("aria-expanded", "true");
  };

  const stop = () => {
    clearTimeout(timer);
    controller?.abort();
  };

  const close = () => {
    stop();
    activate(-1);
    panel.hidden = true;
    input.setAttribute("aria-expanded", "false");
  };

  const link = (url, ...content) => {
    const option = create("a", "search-suggestions__option");
    option.href = url;
    option.tabIndex = -1;
    option.setAttribute("role", "option");
    option.setAttribute("aria-selected", "false");
    option.append(...content);
    return option;
  };

  const suggestion = ({ name, url, imageUrl, priceText, changeText, changeDirection }) => {
    const picture = create("span", "search-suggestions__picture");
    if (imageUrl) {
      const image = create("img", "search-suggestions__image");
      image.src = imageUrl;
      image.alt = "";
      image.width = 64;
      image.height = 48;
      picture.append(image);
    }
    const numbers = create("span", "search-suggestions__numbers numeric");
    if (priceText) numbers.append(create("span", "search-suggestions__price", priceText));
    if (changeText) {
      const change = create("span", `search-suggestions__change search-suggestions__change--${changeDirection}`, changeText);
      change.append(create("span", "visually-hidden", ` ${form.dataset.changeWindow}`));
      numbers.append(" ", change);
    }
    return link(url, picture, create("span", "search-suggestions__name", name), " ", numbers);
  };

  const render = (text, groups) => {
    if (!groups.length) {
      show(form.dataset.emptyText);
      return;
    }
    const all = link(
      `${form.action}?${new URLSearchParams({ q: text })}`,
      create("span", "search-suggestions__name", form.dataset.allText.replace("{0}", () => text)),
    );
    show("", ...groups.map(({ type, options: entries }) => {
      const group = create("div", "search-suggestions__group");
      const heading = create("div", "search-suggestions__heading", form.dataset[type]);
      heading.id = `${identifier}-${type}`;
      heading.setAttribute("role", "presentation");
      group.setAttribute("role", "group");
      group.setAttribute("aria-labelledby", heading.id);
      group.append(heading, ...entries.map(suggestion));
      return group;
    }), all);
    options = [...list.querySelectorAll('[role="option"]')];
    options.forEach((option, index) => { option.id = `${identifier}-${index}`; });
  };

  const search = async (text) => {
    controller?.abort();
    if (answers.has(text)) {
      render(text, answers.get(text));
      return;
    }
    controller = new AbortController();
    const { signal } = controller;
    // The first answer has nothing to stand on; later ones replace the list that is already there.
    if (panel.hidden || !options.length) {
      show("");
      list.append(loading.content.cloneNode(true));
    }
    try {
      const response = await fetch(`${form.dataset.suggestionsUrl}?${new URLSearchParams({ q: text })}`, { signal });
      // Typing fast can reach the limit of the server; the list that is there is better than none.
      if (response.status === 429 && options.length) return;
      if (!response.ok) throw new Error(String(response.status));
      const { groups } = await response.json();
      if (signal.aborted) return;
      answers.set(text, groups);
      render(text, groups);
    } catch {
      if (!signal.aborted) close();
    }
  };

  const update = () => {
    clearTimeout(timer);
    const text = input.value.trim();
    if (text.length < minimumLength) close();
    else timer = setTimeout(search, answers.has(text) ? 0 : debounceMilliseconds, text);
  };

  input.addEventListener("input", update);
  input.addEventListener("keydown", (event) => {
    if (event.isComposing) return;
    const step = { ArrowDown: 1, ArrowUp: -1 }[event.key];
    if (step) {
      event.preventDefault();
      if (panel.hidden) update();
      // From the input to the first or last option, through the list, and back to the input.
      else if (options.length) {
        // The visitor walks this list now, so a newer answer must not replace it.
        stop();
        activate(((active + 1 + step + options.length + 1) % (options.length + 1)) - 1);
      }
    } else if (event.key === "Enter" && options[active]) {
      event.preventDefault();
      options[active].click();
    } else if (event.key === "Escape" && !panel.hidden) {
      event.preventDefault();
      close();
    }
  });
  // A press on an option must not take the focus from the input before the click arrives.
  panel.addEventListener("mousedown", (event) => event.preventDefault());
  input.addEventListener("blur", close);
  form.addEventListener("submit", close);
  // Otherwise the page still shows the open list when the visitor comes back to it.
  panel.addEventListener("click", close);

  // Shows the list again after the keyboard of a phone was put away, and for text typed while this file was loading.
  const resume = () => { if (input.value !== input.defaultValue) update(); };
  input.addEventListener("focus", resume);
  if (input === document.activeElement) resume();
};

for (const form of document.querySelectorAll('[data-enhance="search-suggestions"]')) enhance(form);
