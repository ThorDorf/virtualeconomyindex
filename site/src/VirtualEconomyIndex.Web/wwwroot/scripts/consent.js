/* size-budget-bytes: 1280 */
const banner = document.querySelector("[data-consent-banner]");
const { version, maximumAgeDays } = banner.dataset;
const listeners = [];
let settingsButton;
// Where advertising is on, advertising.js says whether this choice is needed: in Europe the message of Google asks instead.
// In the frame of another site no choice can be kept: nothing is asked or measured. A page with data-consent-later leaves the
// question to the next page, and Google measures nothing until it is answered.
let waiting = self !== top || Boolean(document.querySelector("[data-advertising], [data-consent-later]"));

// The cookie holds the choice, the version of the text it answers and the day it was made.
const read = () => {
  const [, choice, chosenVersion] = document.cookie.match(/(?:^|; )cookie-choice=(\w+)\.(\d+)/) ?? [];
  return chosenVersion === version ? choice : undefined;
};
const tell = () => {
  const choice = read();
  if (!choice) return;
  for (const listener of listeners) listener(choice === "accepted");
  if (choice === "accepted") return;
  // Here and not in google-analytics.js, so it also works when that script is switched off or blocked.
  for (const [name] of document.cookie.matchAll(/_ga\w*(?==)/g)) {
    document.cookie = `${name}=;max-age=0;path=/`;
    document.cookie = `${name}=;max-age=0;path=/;domain=${location.hostname}`;
  }
};

const write = (choice) => {
  const today = new Date().toISOString().slice(0, 10);
  document.cookie = `cookie-choice=${choice}.${version}.${today};max-age=${maximumAgeDays * 86400};path=/;samesite=lax`;
  tell();
};
const show = () => {
  banner.hidden = waiting || Boolean(read());
};

document.addEventListener("click", ({ target }) => {
  const choice = target.closest("[data-consent-choice]")?.dataset.consentChoice;
  if (choice) {
    banner.hidden = true;
    settingsButton?.focus();
    settingsButton = undefined;
    write(choice);
  } else if (target.closest("[data-consent-settings]")) {
    settingsButton = target.closest("[data-consent-settings]");
    banner.hidden = false;
    banner.focus();
  }
});
// The choice may have changed on another page: after the back button, or in another tab.
addEventListener("pageshow", ({ persisted }) => {
  if (!persisted) return;
  show();
  tell();
});
document.addEventListener("visibilitychange", () => {
  if (!document.hidden) tell();
});
show();

/* Calls the listener with true or false: now when the visitor has chosen, and whenever the choice may have changed. */
window.virtualEconomyIndexConsent = {
  onChange(listener) {
    listeners.push(listener);
    const choice = read();
    if (choice) listener(choice === "accepted");
  },
  /* Shows the choice to a visitor who has not made it, or with false leaves the question to someone else. */
  ask(wanted = true) {
    waiting = !wanted || self !== top;
    show();
  },
  /* Records an answer given elsewhere; an earlier answer given there does not undo a choice made here since. */
  answer(accepted, isNew) {
    if (isNew || !read()) write(accepted ? "accepted" : "declined");
  },
};
