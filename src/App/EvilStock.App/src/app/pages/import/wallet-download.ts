import { Component, Injectable, inject, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { WalletDownloadsService, getWalletDownloadStateResource } from '../../api/generated';
import type { WalletDownloadStateItem } from '../../api/generated/model';
import { freshRead } from '../../cache/api-cache';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { formatCount, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { DownloadCard } from './download-card';
import { DownloadSource } from './download-source';

@Injectable()
class WalletSource extends DownloadSource {
  private readonly downloads = inject(WalletDownloadsService);

  readonly state = getWalletDownloadStateResource({ context: freshRead() });

  ready(state: WalletDownloadStateItem): boolean {
    return state.addresses > 0;
  }

  request() {
    return this.downloads.createWalletDownload();
  }
}

@Component({
  selector: 'app-wallet-download',
  providers: [WalletSource, { provide: DownloadSource, useExisting: WalletSource }],
  imports: [Alert, Button, DownloadCard, Icon, RouterLink],
  templateUrl: './wallet-download.html',
  styleUrl: './wallet-download.css',
})
export class WalletDownload {
  protected readonly source = inject(WalletSource);

  /** After every download that ended. */
  readonly downloaded = output();

  /** Reads the state again after another card changed the account. */
  reload(): void {
    this.source.state.reload();
  }

  protected addressesIn(addresses: number, networks: number): string {
    return `${formatCount(addresses)} ${plural(addresses, 'adresa', 'adresy', 'adres')} v ${formatCount(networks)} ${plural(networks, 'síti', 'sítích', 'sítích')}`;
  }
}
