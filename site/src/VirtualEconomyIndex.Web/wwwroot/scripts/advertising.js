/* size-budget-bytes: 2048 */
const settings = document.querySelector("[data-advertising]");
const { advertising: client, unit, scriptUrl, serveWithoutConsent } = settings.dataset;
const consent = window.virtualEconomyIndexConsent;
const slots = [...document.querySelectorAll("[data-advertising-slot]")].filter((slot) => slot.getClientRects().length);
let answered = false;
let askedByGoogle = false;
let observer;

const showPromotion = (slot) => {
  slot.querySelector("ins")?.remove();
  slot.querySelector("[data-house-promotion]").hidden = false;
};

const fill = (slot) => {
  const box = slot.querySelector(".advertising-slot__creative");
  const advertisement = document.createElement("ins");
  advertisement.className = "adsbygoogle";
  // Exactly the space the slot already takes, so nothing on the page moves.
  Object.assign(advertisement.style, { display: "block", width: `${box.clientWidth}px`, height: `${box.clientHeight}px` });
  Object.assign(advertisement.dataset, { adClient: client, adSlot: unit });
  new MutationObserver(() => {
    if (advertisement.dataset.adStatus === "unfilled") showPromotion(slot);
  }).observe(advertisement, { attributeFilter: ["data-ad-status"] });
  box.append(advertisement);
  window.adsbygoogle.push({});
};

const emptySlots = () => slots.filter((slot) => !slot.querySelector("ins"));

const fillSlots = () => {
  if (observer) return;
  // A slot asks for its advertisement when it is less than one screen away.
  observer = new IntersectionObserver(
    (entries) => {
      for (const { isIntersecting, target } of entries) {
        if (!isIntersecting) continue;
        observer.unobserve(target);
        fill(target);
      }
    },
    { rootMargin: "100% 0px" },
  );
  for (const slot of emptySlots()) {
    slot.querySelector("[data-house-promotion]").hidden = true;
    observer.observe(slot);
  }
};

const stopFilling = () => {
  observer?.disconnect();
  observer = undefined;
  emptySlots().forEach(showPromotion);
};

// Google is blocked, silent or not needed: our own cookie choice, and our own promotions in the slots.
const giveUp = () => {
  if (answered) return;
  answered = true;
  consent.ask();
  slots.forEach(showPromotion);
};

// The standard interface of consent platforms: https://github.com/InteractiveAdvertisingBureau/GDPR-Transparency-and-Consent-Framework
const listen = () =>
  window.__tcfapi("addEventListener", 2, ({ gdprApplies, eventStatus, purpose }, success) => {
    if (!success) return;
    if (gdprApplies === false) {
      answered = true;
      consent.ask();
      fillSlots();
    } else if (eventStatus === "cmpuishown") {
      answered = askedByGoogle = true;
      consent.ask(false);
    } else if (eventStatus === "tcloaded" || eventStatus === "useractioncomplete") {
      answered = askedByGoogle = true;
      if (purpose?.consents?.[1] || serveWithoutConsent === "true") fillSlots();
      else stopFilling();
      window.googlefc.callbackQueue.push({
        CONSENT_MODE_DATA_READY() {
          // 1: accepted, 2: declined, anything else: the message of Google does not ask about statistics.
          const statistics = window.googlefc.getGoogleConsentModeValues().analyticsStoragePurposeConsentStatus;
          if (statistics === 1 || statistics === 2) consent.answer(statistics === 1, eventStatus === "useractioncomplete");
          else consent.ask();
        },
      });
    }
  });

if (slots.length && !("advertisingFree" in document.documentElement.dataset)) {
  window.adsbygoogle = window.adsbygoogle || [];
  window.googlefc = window.googlefc || {};
  window.googlefc.callbackQueue = window.googlefc.callbackQueue || [];
  window.googlefc.callbackQueue.push({ CONSENT_API_READY: listen });
  consent.onChange((accepted) => {
    window.adsbygoogle.requestNonPersonalizedAds = accepted ? 0 : 1;
  });

  // Before the listener of consent.js, which opens our own choice.
  document.addEventListener(
    "click",
    (event) => {
      if (!askedByGoogle || !event.target.closest("[data-consent-settings]")) return;
      event.stopImmediatePropagation();
      window.googlefc.showRevocationMessage();
      window.googlefc.callbackQueue.push({ CONSENT_API_READY: listen });
    },
    { capture: true },
  );

  const script = document.createElement("script");
  script.async = true;
  script.crossOrigin = "anonymous";
  script.src = `${scriptUrl}?client=${client}`;
  script.addEventListener("error", giveUp);
  script.addEventListener("load", () => setTimeout(giveUp, 5000));
  document.head.append(script);
} else {
  consent.ask();
}
