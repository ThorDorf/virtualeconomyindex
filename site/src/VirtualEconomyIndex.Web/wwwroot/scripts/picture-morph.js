/* size-budget-bytes: 730 */
// The picture that is tapped grows into the large picture of the page it leads to. Browsers without page transitions just open the page.
const parts = ".item-card, .item-graph-tile, .market-map__tile, .budget-row__item, .item-wall__tile, .mover";
let tapped = [];

const release = () => {
  for (const picture of tapped) picture.style.viewTransitionName = "";
  tapped = [];
};

const pictureOf = (event) => event.target.closest(parts)?.querySelector("img.item-image, picture.item-image");

// The large file is asked for while the finger is still down.
addEventListener("pointerdown", (event) => {
  const large = pictureOf(event)?.srcset?.split(" ")[0];
  if (large) new Image().src = large;
}, { passive: true });

addEventListener("click", (event) => {
  const picture = pictureOf(event);
  if (!picture || !event.target.closest("a")) return;
  release();
  tapped = [picture, ...document.querySelectorAll(".item-stage__image, .item-front__picture, .item-front__card")];
  for (const other of tapped) other.style.viewTransitionName = "none";
  picture.style.viewTransitionName = "item-picture";
}, true);

addEventListener("pageshow", (event) => event.persisted && release());
