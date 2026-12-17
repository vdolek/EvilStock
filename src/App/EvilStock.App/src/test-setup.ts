// jsdom has the dialog element without its modal methods.
HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
  this.open = true;
};
HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
  if (!this.open) return;
  this.open = false;
  this.dispatchEvent(new Event('close'));
};
// jsdom has no popover methods and lays out no text range.
HTMLElement.prototype.showPopover = function () {
  /* The tests read the hidden attribute. */
};
HTMLElement.prototype.hidePopover = function () {
  /* The tests read the hidden attribute. */
};
Range.prototype.getBoundingClientRect = () => new DOMRect();
