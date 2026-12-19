import { Component } from '@angular/core';
import { DataSource } from '../../api/generated/model';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { AccountList } from './account-list';
import { importCrumbs } from './crumbs';
import { PricePending } from './price-pending';
import { RunHistory } from './run-history';
import { Trading212Download } from './trading212-download';

@Component({
  selector: 'app-trading212',
  imports: [AccountList, Columns, PageHeader, PricePending, RunHistory, Trading212Download],
  template: `
    <app-page-header
      heading="Trading 212"
      icon="chart-infographic"
      subtitle="Účet Invest se stahuje automaticky"
      [crumbs]="crumbs"
    />
    <app-price-pending #prices />
    <app-columns>
      <app-trading212-download #download main (downloaded)="runs.reload(); prices.refresh(); accounts.reload()" />
      <app-account-list
        #accounts
        side
        platform="Trading212"
        [renamable]="false"
        (changed)="download.reload(); runs.reload(); prices.refresh()"
      />
    </app-columns>
    <app-run-history #runs [sources]="sources" [automatic]="true" />
  `,
  styleUrl: '../page.css',
})
export class Trading212 {
  protected readonly crumbs = importCrumbs;
  protected readonly sources = [DataSource.Trading212];
}
