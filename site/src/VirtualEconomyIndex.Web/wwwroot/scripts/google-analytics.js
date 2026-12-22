/* size-budget-bytes: 1024 */
const { googleAnalytics: identifier, hostName, cookieDays } = document.querySelector("[data-google-analytics]").dataset;
let loaded = false;

window.dataLayer = window.dataLayer || [];
// Google's tag reads the arguments object itself, not an array.
function gtag() {
  window.dataLayer.push(arguments);
}

// Only campaign parameters leave the site: anything else in an address may hold a key or something a visitor typed.
const pageAddress = () => {
  const campaign = new URLSearchParams([...new URLSearchParams(location.search)].filter(([name]) => name.startsWith("utm_")));
  return location.origin + location.pathname + (campaign.size ? `?${campaign}` : "");
};
// The title of a search page repeats what the visitor typed.
const pageTitle = () => (location.pathname.startsWith("/search/") ? "Search" : document.title);
const referrer = () =>
  document.referrer.startsWith(`${location.origin}/`) ? `${location.origin}/` : document.referrer.split(/[?#]/)[0];

const load = () => {
  loaded = true;
  gtag("consent", "default", {
    ad_storage: "denied",
    ad_user_data: "denied",
    ad_personalization: "denied",
    analytics_storage: "granted",
  });
  // Not in "config": the live tag ignores them there and sends the full address.
  gtag("set", {
    page_location: pageAddress(),
    page_title: pageTitle(),
    page_referrer: referrer(),
    // This host only: the cookies are not sent to subdomains.
    cookie_domain: "none",
    cookie_expires: cookieDays * 86400,
    cookie_update: false,
  });
  gtag("js", new Date());
  gtag("config", identifier);
  const tag = document.createElement("script");
  tag.async = true;
  tag.src = `https://www.googletagmanager.com/gtag/js?id=${identifier}`;
  document.head.append(tag);
};

if (location.hostname === hostName) {
  window.virtualEconomyIndexConsent.onChange((accepted) => {
    window[`ga-disable-${identifier}`] = !accepted;
    if (accepted && !loaded) load();
  });
}
