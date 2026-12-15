import { DOCUMENT, Injectable, effect, inject, signal } from '@angular/core';

const storageKey = 'evilstock.private-mode';

/** The private mode blurs amounts, coin quantities and share counts; the device remembers it. */
@Injectable({ providedIn: 'root' })
export class PrivateMode {
  private readonly document = inject(DOCUMENT);
  private readonly storage = blockable(() => this.document.defaultView?.localStorage);

  readonly on = signal(blockable(() => this.storage?.getItem(storageKey)) === 'on');

  constructor() {
    effect(() => {
      const on = this.on();
      this.document.documentElement.classList.toggle('private-mode', on);
      blockable(() => {
        if (on) this.storage?.setItem(storageKey, 'on');
        else this.storage?.removeItem(storageKey);
      });
    });
  }

  toggle(): void {
    this.on.update((on) => !on);
  }
}

/** Runs a storage access the browser may refuse; the mode then lasts only for the page. */
function blockable<T>(access: () => T): T | undefined {
  try {
    return access();
  } catch {
    return undefined;
  }
}
