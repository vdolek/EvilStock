import { Component, Injectable, inject, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Trading212DownloadsService, getTrading212DownloadStateResource } from '../../api/generated';
import type { Trading212DownloadStateItem } from '../../api/generated/model';
import { freshRead } from '../../cache/api-cache';
import { Alert } from '../../ui/alert/alert';
import { DownloadCard } from './download-card';
import { DownloadSource } from './download-source';

@Injectable()
class Trading212Source extends DownloadSource {
  private readonly downloads = inject(Trading212DownloadsService);

  readonly state = getTrading212DownloadStateResource({ context: freshRead() });

  ready(state: Trading212DownloadStateItem): boolean {
    return state.configured;
  }

  request() {
    return this.downloads.createTrading212Download();
  }
}

@Component({
  selector: 'app-trading212-download',
  providers: [{ provide: DownloadSource, useClass: Trading212Source }],
  imports: [Alert, DownloadCard, RouterLink],
  template: `
    <app-download-card
      heading="Stažení účtu"
      icon="cloud-download"
      subtitle="Čte se z API Trading 212"
      of="Trading 212"
      runningText="Stahuji účet Trading 212…"
      (downloaded)="downloaded.emit()"
    >
      <app-alert blocked tone="info" iconName="key">
        Klíč k API Trading 212 není nastaven. <a routerLink="/settings/connections">Nastavit v Připojení</a>
      </app-alert>
      <app-alert refused tone="info">
        Klíč k API Trading 212 není nastaven. <a routerLink="/settings/connections">Nastavit v Připojení</a>
      </app-alert>
    </app-download-card>
  `,
  styleUrl: './trading212-download.css',
})
export class Trading212Download {
  private readonly source = inject(DownloadSource);

  /** After every download that ended. */
  readonly downloaded = output();

  /** Reads the state again after another card changed the account. */
  reload(): void {
    this.source.state.reload();
  }
}
