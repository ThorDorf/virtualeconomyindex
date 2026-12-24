/* size-budget-bytes: 256 */
// A picture its source no longer has leaves its place empty, in place of the sign of a broken picture.
const hide = (picture) => { picture.style.visibility = "hidden"; };
addEventListener("error", ({ target }) => target instanceof HTMLImageElement && hide(target), true);
for (const picture of document.images) if (picture.complete && picture.currentSrc && !picture.naturalWidth) hide(picture);
