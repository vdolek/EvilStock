import { DOCUMENT, Injectable, effect, inject, signal } from '@angular/core';

const storageKey = 'evilstock.private-mode';

/** The private mode blurs amounts, coin quantities and share counts; the device remembers it. */
@Injectable({ providedIn: 'root' })
export class PrivateMode {
  private readonly document = inject(DOCUMENT);
  private readonly storage = this.document.defaultView?.localStorage;

  readonly on = signal(this.storage?.getItem(storageKey) === 'on');

  constructor() {
    effect(() => {
      const on = this.on();
      this.document.documentElement.classList.toggle('private-mode', on);
      if (on) this.storage?.setItem(storageKey, 'on');
      else this.storage?.removeItem(storageKey);
    });
  }

  toggle(): void {
    this.on.update((on) => !on);
  }
}
