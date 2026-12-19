import { Component } from '@angular/core';
import { DataSource } from '../../api/generated/model';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { AccountList } from './account-list';
import { AccountUpload } from './account-upload';
import { importCrumbs } from './crumbs';
import { PricePending } from './price-pending';
import { RunHistory } from './run-history';
import { WalletDownload } from './wallet-download';

@Component({
  selector: 'app-trezor',
  imports: [AccountList, AccountUpload, Columns, PageHeader, PricePending, RunHistory, WalletDownload],
  template: `
    <app-page-header
      heading="Trezor"
      icon="shield-lock"
      subtitle="Stažení z veřejných adres, nákupy z AnyCoinu a exporty Trezor Suite"
      [crumbs]="crumbs"
    />
    <app-price-pending #prices />
    <app-columns>
      <app-account-upload
        #upload
        main
        [sources]="['AnyCoin', 'Trezor']"
        (uploaded)="runs.reload(); prices.refresh(); accounts.reload()"
        (accountAdded)="runs.reloadNames(); accounts.reload()"
      />
      <app-wallet-download #wallet side (downloaded)="runs.reload(); prices.refresh(); accounts.reload()" />
      <app-account-list
        #accounts
        side
        platform="Trezor"
        (changed)="upload.reloadAccounts(); wallet.reload(); runs.reload(); prices.refresh()"
      />
    </app-columns>
    <app-run-history #runs [sources]="sources" [automatic]="true" />
  `,
  styleUrl: '../page.css',
})
export class Trezor {
  protected readonly crumbs = importCrumbs;
  protected readonly sources = [DataSource.Trezor, DataSource.AnyCoin, DataSource.Blockchain];
}
