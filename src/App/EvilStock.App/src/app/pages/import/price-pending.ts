import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { getPriceDownloadStateResource } from '../../api/generated';
import { Icon } from '../../ui/icon/icon';
import { Spinner } from '../../ui/spinner/spinner';
import { followPendingDownload } from './pending-download';

/** The download of prices an import started, followed until it ends; nothing before an import. */
@Component({
  selector: 'app-price-pending',
  imports: [Icon, RouterLink, Spinner],
  template: `
    @if (pending()) {
      <a class="chip" routerLink="/import/prices"><app-spinner text="Stahuji ceny nových transakcí" /></a>
    } @else if (finished()) {
      <a class="chip done" routerLink="/import/prices"><app-icon name="circle-check" />Ceny stažené</a>
    }
  `,
  styleUrl: './price-pending.css',
})
export class PricePending {
  private readonly state = getPriceDownloadStateResource();
  protected readonly finished = signal(false);
  private readonly follow = followPendingDownload(
    this.state,
    (value) => value.pending,
    () => {
      this.finished.set(true);
    },
  );
  protected readonly pending = this.follow.pending;

  /** Follows the download an import may have started. */
  refresh(): void {
    this.finished.set(false);
    this.follow.expect();
    this.state.reload();
  }
}
