import { Component, input } from '@angular/core';
import { Alert } from '../ui/alert/alert';
import { PriceDownload, priceDownloadLimitNote } from './price-download';

/** What a page's price download is doing or ended with: a download of new prices, a skip, the limit, a failure. */
@Component({
  selector: 'app-price-download-alerts',
  imports: [Alert],
  template: `
    @if (download().pending()) {
      <app-alert tone="info">Stahuji ceny nově nahraných transakcí. {{ refreshes() }}</app-alert>
    }
    @switch (download().outcome()) {
      @case ('skipped') {
        <app-alert tone="info">Právě běží jiné stažení. {{ later() }}</app-alert>
      }
      @case ('limited') {
        <app-alert tone="warning">{{ limitNote }}</app-alert>
      }
      @case ('failed') {
        <app-alert tone="error">Stažení se nepodařilo spustit. Zkuste to znovu.</app-alert>
      }
    }
  `,
  styles: `
    :host {
      display: contents;
    }

    app-alert {
      margin-block: var(--alert-margin);
    }

    app-alert + app-alert {
      margin-top: 0;
    }
  `,
})
export class PriceDownloadAlerts {
  readonly download = input.required<PriceDownload>();
  /** The page refreshing itself: `Přehled se pak sám obnoví.` */
  readonly refreshes = input.required<string>();
  /** The page to refresh later: `Přehled obnovte za chvíli.` */
  readonly later = input.required<string>();

  protected readonly limitNote = priceDownloadLimitNote;
}
