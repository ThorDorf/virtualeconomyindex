/* size-budget-bytes: 1024 */
const banner = document.querySelector("[data-consent-banner]");
const { version, maximumAgeDays } = banner.dataset;
const listeners = [];
let settingsButton;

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

document.addEventListener("click", ({ target }) => {
  const choice = target.closest("[data-consent-choice]")?.dataset.consentChoice;
  if (choice) {
    const today = new Date().toISOString().slice(0, 10);
    document.cookie = `cookie-choice=${choice}.${version}.${today};max-age=${maximumAgeDays * 86400};path=/;samesite=lax`;
    banner.hidden = true;
    settingsButton?.focus();
    settingsButton = undefined;
    tell();
  } else if (target.closest("[data-consent-settings]")) {
    settingsButton = target.closest("[data-consent-settings]");
    banner.hidden = false;
    banner.focus();
  }
});
// The choice may have changed on another page: after the back button, or in another tab.
addEventListener("pageshow", ({ persisted }) => {
  if (!persisted) return;
  banner.hidden = Boolean(read());
  tell();
});
document.addEventListener("visibilitychange", () => {
  if (!document.hidden) tell();
});
banner.hidden = Boolean(read());

/* Calls the listener with true or false: now when the visitor has chosen, and whenever the choice may have changed. */
window.virtualEconomyIndexConsent = {
  onChange(listener) {
    listeners.push(listener);
    const choice = read();
    if (choice) listener(choice === "accepted");
  },
};
