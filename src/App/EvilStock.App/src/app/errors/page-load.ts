import { DOCUMENT, Injectable, inject } from '@angular/core';

const key = (name: string): string => `evilstock.reloaded.${name}`;

/** Loads the whole application anew. */
@Injectable({ providedIn: 'root' })
export class PageLoad {
  private readonly document = inject(DOCUMENT);

  reload(): void {
    this.document.location.reload();
  }

  open(url: string): void {
    this.document.location.assign(url);
  }

  /**
   * Opens the address anew after a module of it did not load, as a deployment removes the files of the build before.
   * Only online, and once for the name until `loaded` says the module came.
   */
  recover(name: string, url = this.document.location.href): void {
    if (!navigator.onLine || sessionStorage.getItem(key(name))) return;
    sessionStorage.setItem(key(name), '1');
    this.open(url);
  }

  loaded(name: string): void {
    sessionStorage.removeItem(key(name));
  }
}
