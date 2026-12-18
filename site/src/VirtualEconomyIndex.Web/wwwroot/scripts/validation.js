/* size-budget-bytes: 2048 */
const endpoint = "/validation/events/";
const send = (experimentKey, armKey, eventName) =>
  navigator.sendBeacon(endpoint, new Blob([JSON.stringify({ experimentKey, armKey, eventName })], { type: "application/json" }));

const isoWeek = (now) => {
  const day = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), now.getUTCDate()));
  day.setUTCDate(day.getUTCDate() + 4 - (day.getUTCDay() || 7));
  return Math.ceil(((day - Date.UTC(day.getUTCFullYear(), 0, 1)) / 864e5 + 1) / 7);
};

const draw = (arms, rule) => {
  if (rule === "week") return arms[isoWeek(new Date()) % arms.length];
  let point = Math.random() * arms.reduce((sum, arm) => sum + arm.weight, 0);
  return arms.find((arm) => (point -= arm.weight) < 0) || arms[arms.length - 1];
};

for (const element of document.querySelectorAll("[data-validation-experiment]")) {
  const experimentKey = element.dataset.validationExperiment;
  const arms = (element.dataset.validationArms || "").split(",").filter(Boolean).map((entry) => {
    const [name, weight] = entry.split(":");
    return { name, weight: Number(weight) || 1 };
  });
  if (!arms.length) continue;
  const arm = draw(arms, (element.dataset.validationRule || "").toLowerCase()).name;
  const template = [...element.querySelectorAll("template[data-validation-arm]")].find((item) => item.dataset.validationArm === arm);
  if (template) element.append(template.content.cloneNode(true));
  send(experimentKey, arm, "exposure");
  element.addEventListener("click", (event) => {
    const target = event.target.closest && event.target.closest("[data-validation-event]");
    if (target && element.contains(target)) send(experimentKey, arm, target.dataset.validationEvent);
  });
}

const query = new URLSearchParams(location.search);
const arrival = query.get("validation-arrival");
if (arrival) {
  const clean = (value) => (value || "").toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");
  const arm = [clean(query.get("utm_source")), clean(query.get("utm_campaign"))].filter(Boolean).join("-").slice(0, 40).replace(/-$/, "");
  if (arm) send(arrival, arm, "arrival");
}
