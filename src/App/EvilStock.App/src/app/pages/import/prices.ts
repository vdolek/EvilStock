import { Component } from '@angular/core';
import { DataSource } from '../../api/generated/model';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { importCrumbs } from './crumbs';
import { PriceSources } from './price-sources';
import { RunHistory } from './run-history';

@Component({
  selector: 'app-prices',
  imports: [Columns, PageHeader, PriceSources, RunHistory],
  template: `
    <app-page-header
      heading="Ceny a kurzy"
      icon="report-money"
      subtitle="Kurzy ČNB, inflace ČSÚ a ceny z Yahoo Finance se stahují automaticky"
      [crumbs]="crumbs"
    />
    <app-columns>
      <app-price-sources main #prices (downloaded)="runs.reload()" />
    </app-columns>
    <app-run-history #runs [sources]="sources" [automatic]="true" (deleted)="prices.reload()" />
  `,
  styleUrl: '../page.css',
})
export class Prices {
  protected readonly crumbs = importCrumbs;
  protected readonly sources = [DataSource.Cnb, DataSource.Csu, DataSource.Yahoo];
}
