/* size-budget-bytes: 256 */
// Pasting is the last step: nobody has to look for the button below thousands of lines.
const form = document.querySelector('[data-enhance="bring-items"]');
form.addEventListener("paste", () => setTimeout(() => form.requestSubmit()));
