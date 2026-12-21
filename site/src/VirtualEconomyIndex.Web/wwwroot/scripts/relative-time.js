/* size-budget-bytes: 1024 */
const minute = 60000;
const hour = 60 * minute;
const day = 24 * hour;
const zoneFormat = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit', hourCycle: 'h23', timeZoneName: 'short' });
const selector = 'time[data-enhance="relative-time"]';

function phrase(element, unit, count) {
  return count === 1 ? element.dataset[unit + 'One'] : element.dataset[unit + 'Many'].replace('{0}', count);
}

function refresh() {
  const now = Date.now();
  for (const element of document.querySelectorAll(selector)) {
    const instant = Date.parse(element.dateTime);
    const age = now - instant;
    const words = age < 0 || age >= 7 * day ? element.dataset.date
      : age < minute ? element.dataset.justNow
      : age < hour ? phrase(element, 'minutes', Math.floor(age / minute))
      : age < day ? phrase(element, 'hours', Math.floor(age / hour))
      : phrase(element, 'days', Math.floor(age / day));
    element.lastChild.nodeValue = (element.firstElementChild ? ' ' : '') + words;
    element.title = zoneFormat.format(instant);
  }
}

if (document.querySelector(selector)) {
  refresh();
  setInterval(refresh, minute);
}
