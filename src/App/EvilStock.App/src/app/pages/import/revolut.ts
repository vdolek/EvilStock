import { Component } from '@angular/core';
import { DataSource } from '../../api/generated/model';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { AccountUpload } from './account-upload';
import { importCrumbs } from './crumbs';
import { PriceSources } from './price-sources';
import { RunHistory } from './run-history';

@Component({
  selector: 'app-revolut',
  imports: [AccountUpload, Columns, PageHeader, PriceSources, RunHistory],
  template: `
    <app-page-header
      heading="Revolut"
      icon="credit-card"
      subtitle="Výpis kryptoměn z Revolutu, jeden soubor CSV za účet"
      [crumbs]="crumbs"
    />
    <app-columns>
      <app-account-upload
        main
        [sources]="['Revolut']"
        (uploaded)="runs.reload(); prices.refresh()"
        (accountAdded)="runs.reloadNames()"
      />
      <app-price-sources side #prices />
    </app-columns>
    <app-run-history #runs [sources]="sources" (deleted)="prices.reload()" />
  `,
  styleUrl: '../page.css',
})
export class Revolut {
  protected readonly crumbs = importCrumbs;
  protected readonly sources = [DataSource.Revolut];
}
