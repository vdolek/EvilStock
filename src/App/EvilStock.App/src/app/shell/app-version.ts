import { Component, computed, signal } from '@angular/core';
import { getVersionResource } from '../api/generated/version/version.resource';
import { Dialog } from '../ui/dialog/dialog';
import { formatDateTime } from '../ui/format';

/** The version of the application as a small text; a press opens the details of its build. */
@Component({
  selector: 'app-version',
  imports: [Dialog],
  template: `
    @if (build(); as build) {
      <button
        type="button"
        aria-haspopup="dialog"
        [attr.aria-label]="'Verze ' + build.version"
        (click)="open.set(true)"
      >
        {{ build.version }}
      </button>
      <app-dialog heading="EvilStock" logo="icon.svg" [dismissible]="true" [(open)]="open">
        <ng-container dialogSubtitle>Verze {{ build.version }}</ng-container>
        <dl>
          <dt>Commit</dt>
          <dd>{{ build.commit?.slice(0, 7) ?? '–' }}</dd>
          <dt>Datum commitu</dt>
          <dd>{{ build.committedAt ? formatDateTime(build.committedAt) : '–' }}</dd>
          <dt>Sestaveno</dt>
          <dd>{{ build.builtAt ? formatDateTime(build.builtAt) : '–' }}</dd>
        </dl>
      </app-dialog>
    }
  `,
  styleUrl: './app-version.css',
})
export class AppVersion {
  private readonly resource = getVersionResource();

  protected readonly build = computed(() => (this.resource.hasValue() ? this.resource.value() : undefined));
  protected readonly open = signal(false);
  protected readonly formatDateTime = formatDateTime;
}
