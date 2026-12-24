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
  // On the page of a game its items come first.
  const game = form.querySelector('[name="game"]')?.value;
  const inGame = game ? { game } : {};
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

  const suggestion = (type, { name, url, imageUrl, priceText, changeText, changeDirection, gameName, tint, isFramed }) => {
    const [kind, ...rest] = name.replace("\u2605 ", "").split(" | ");
    const title = rest.join(", ") || kind;
    const label = [rest.length ? kind : "", type === "items" || type === "cases" ? gameName : form.dataset[type]].filter(Boolean).join(", ");
    const words = create("span", "search-suggestions__name", title);
    words.append(" ", create("span", "search-suggestions__label", label));
    const content = [words];
    if (imageUrl) {
      const picture = create("span", `search-suggestions__picture${isFramed ? " search-suggestions__picture--framed" : ""}`);
      const image = create("img", "search-suggestions__image");
      image.src = imageUrl;
      image.alt = "";
      picture.dataset.itemTint = tint;
      picture.append(image);
      content.unshift(picture);
    }
    if (priceText) {
      const numbers = create("span", "search-suggestions__numbers numeric", priceText);
      if (changeText) {
        const change = create("span", `search-suggestions__change search-suggestions__change--${changeDirection}`, changeText);
        change.append(create("span", "visually-hidden", ` ${form.dataset.changeWindow}`));
        numbers.append(" ", change);
      }
      content.push(" ", numbers);
    }
    return link(url, ...content);
  };

  const render = (text, groups) => {
    if (!groups.length) {
      show(form.dataset.emptyText);
      return;
    }
    const all = link(`${form.action}?${new URLSearchParams({ q: text, ...inGame })}`, create("span", "search-suggestions__name", form.dataset.allText.replace("{0}", () => text)));
    const shown = [...groups.flatMap(({ type, options: entries }) => entries.map((entry) => suggestion(type, entry))), all];
    show("", ...shown);
    options = shown;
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
      const response = await fetch(`${form.dataset.suggestionsUrl}?${new URLSearchParams({ q: text, ...inGame })}`, { signal });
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
