/* size-budget-bytes: 1024 */
/* Visitors in these countries are led to their own eBay; the numbers are eBay's own (developer.ebay.com, "ref-epn-link"). */
const sites = {
  "co.uk": ["710-53481-19255-0", 3, /^Europe\/(London|Belfast|Jersey|Guernsey|Isle_of_Man)$/],
  ie: ["5282-53468-19255-0", 205, /^Europe\/Dublin$/],
  "com.au": ["705-53470-19255-0", 15, /^Australia\//],
  ca: ["706-53473-19255-0", 2, /^(Canada\/|America\/(Toronto|Montreal|Vancouver|Edmonton|Calgary|Winnipeg|Regina|Halifax|Moncton|St_Johns)$)/],
};
const zone = Intl.DateTimeFormat().resolvedOptions().timeZone ?? "";
const own = Object.entries(sites).find(([, site]) => site[2].test(zone));
const run = () => {
  for (const link of document.querySelectorAll('a[data-enhance="ebay-link"]')) {
    if (!own) break;
    const url = new URL(link.href);
    url.hostname = "www.ebay." + own[0];
    url.searchParams.set("mkrid", own[1][0]);
    url.searchParams.set("siteid", own[1][1]);
    link.href = url.href;
  }
};
const count = (event) => {
  if (event.button < 2 && event.target.closest?.('a[data-enhance="ebay-link"]')) navigator.sendBeacon("/go/ebay/pressed/");
};
run();
addEventListener("content-replaced", run);
addEventListener("click", count);
addEventListener("auxclick", count);
