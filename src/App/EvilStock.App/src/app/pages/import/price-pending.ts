import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { getPriceDownloadStateResource } from '../../api/generated';
import { Icon } from '../../ui/icon/icon';
import { Spinner } from '../../ui/spinner/spinner';
import { freshRead } from '../../cache/api-cache';
import { followPendingDownload } from './pending-download';

/**
 * The download of prices an import on the page started, followed until it ends; nothing before an import. It sits
 * over the page header's right end, on a phone above the tab bar, so it moves nothing.
 */
@Component({
  selector: 'app-price-pending',
  imports: [Icon, RouterLink, Spinner],
  template: `
    @if (following() && pending()) {
      <a class="chip" routerLink="/import/prices"><app-spinner text="Stahuji ceny nových transakcí" /></a>
    } @else if (following() && finished()) {
      <a class="chip done" routerLink="/import/prices"><app-icon name="circle-check" />Ceny stažené</a>
    }
  `,
  styleUrl: './price-pending.css',
})
export class PricePending {
  private readonly state = getPriceDownloadStateResource({ context: freshRead() });
  protected readonly following = signal(false);
  protected readonly finished = signal(false);
  private seenPending = false;
  private readonly follow = followPendingDownload(
    this.state,
    (value) => {
      if (value.pending && this.following()) this.seenPending = true;
      return value.pending;
    },
    () => {
      if (this.seenPending) this.finished.set(true);
    },
  );
  protected readonly pending = this.follow.pending;

  /** Follows the download an import may have started. */
  refresh(): void {
    this.following.set(true);
    this.finished.set(false);
    this.seenPending = false;
    this.follow.expect();
    this.state.reload();
  }
}
