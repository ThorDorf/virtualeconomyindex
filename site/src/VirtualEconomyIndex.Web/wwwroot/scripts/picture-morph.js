/* size-budget-bytes: 800 */
// The picture that is tapped grows into the large picture of the page it leads to. Browsers without page transitions just open the page.
const parts = ".item-shelf__place, .item-card, .item-graph-tile, .game-start li, .database__rows li, .mover, .price-ladder__step, .item-worth__match";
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
  tapped = [picture, ...document.querySelectorAll(".item-stage__image, [data-place=current] > *")];
  for (const other of tapped) other.style.viewTransitionName = "none";
  picture.style.viewTransitionName = "item-picture";
}, true);

addEventListener("pageshow", (event) => event.persisted && release());
