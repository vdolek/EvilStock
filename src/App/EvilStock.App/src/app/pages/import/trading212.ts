import { Component } from '@angular/core';
import { DataSource } from '../../api/generated/model';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { importCrumbs } from './crumbs';
import { PriceSources } from './price-sources';
import { RunHistory } from './run-history';
import { Trading212Download } from './trading212-download';

@Component({
  selector: 'app-trading212',
  imports: [Columns, PageHeader, PriceSources, RunHistory, Trading212Download],
  template: `
    <app-page-header
      heading="Trading 212"
      icon="chart-candle"
      subtitle="Účet Invest se stahuje automaticky"
      [crumbs]="crumbs"
    />
    <app-columns>
      <app-trading212-download main (downloaded)="runs.reload(); prices.refresh()" />
      <app-price-sources side #prices />
    </app-columns>
    <app-run-history #runs [sources]="sources" [automatic]="true" (deleted)="prices.reload()" />
  `,
  styleUrl: '../page.css',
})
export class Trading212 {
  protected readonly crumbs = importCrumbs;
  protected readonly sources = [DataSource.Trading212];
}
