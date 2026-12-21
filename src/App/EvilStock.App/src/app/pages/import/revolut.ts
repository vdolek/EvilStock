import { Component } from '@angular/core';
import { DataSource } from '../../api/generated/model';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { AccountList } from './account-list';
import { AccountUpload } from './account-upload';
import { PricePending } from './price-pending';
import { RunHistory } from './run-history';

@Component({
  selector: 'app-revolut',
  imports: [AccountList, AccountUpload, Columns, PageHeader, PricePending, RunHistory],
  template: `
    <app-page-header
      heading="Revolut"
      icon="credit-card"
      subtitle="Výpis kryptoměn z Revolutu, jeden soubor CSV za účet"
      [subpage]="true"
    />
    <app-price-pending #prices />
    <app-columns>
      <app-account-upload
        #upload
        main
        [sources]="['Revolut']"
        (uploaded)="runs.reload(); prices.refresh(); accounts.reload()"
        (accountAdded)="runs.reloadNames(); accounts.reload()"
      />
      <app-account-list
        #accounts
        side
        platform="Revolut"
        (changed)="upload.reloadAccounts(); runs.reload(); prices.refresh()"
      />
    </app-columns>
    <app-run-history #runs [sources]="sources" />
  `,
  styleUrl: '../page.css',
})
export class Revolut {
  protected readonly sources = [DataSource.Revolut];
}
