import { Component, DOCUMENT, DestroyRef, inject, signal } from '@angular/core';
import { Button } from '../ui/button/button';
import { Icon } from '../ui/icon/icon';
import { BuildInfo } from './build-info';
import { PageLoad } from '../errors/page-load';

const interval = 15 * 60 * 1000;

/** The bar that offers the version deployed since the application was opened; the cross hides it until the next one. */
@Component({
  selector: 'app-new-version',
  imports: [Button, Icon],
  template: `@if (buildInfo.outdated() && !hidden()) {
    <div class="bar" role="status">
      <app-icon name="refresh" />
      <span class="text"><strong>Je tu nová verze</strong><small>Načtení zachová stránku i výběr.</small></span>
      <button appButton type="button" variant="primary" icon="refresh" [small]="true" (click)="pageLoad.reload()">
        Načíst
      </button>
      <button
        appButton
        type="button"
        variant="ghost"
        icon="x"
        aria-label="Skrýt nabídku nové verze"
        [small]="true"
        [iconOnly]="true"
        (click)="hidden.set(true)"
      ></button>
    </div>
  }`,
  styleUrl: './new-version.css',
  host: { '(document:visibilitychange)': 'check()' },
})
export class NewVersion {
  protected readonly buildInfo = inject(BuildInfo);
  protected readonly pageLoad = inject(PageLoad);
  protected readonly hidden = signal(false);
  private readonly document = inject(DOCUMENT);

  constructor() {
    const timer = setInterval(() => {
      this.check();
    }, interval);
    inject(DestroyRef).onDestroy(() => {
      clearInterval(timer);
    });
  }

  protected check(): void {
    if (this.document.visibilityState === 'visible') this.buildInfo.check();
  }
}
