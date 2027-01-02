import { Component } from '@angular/core';
import { DataSource } from '../../api/generated/model';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { AccountList } from './account-list';
import { PricePending } from './price-pending';
import { RunHistory } from './run-history';
import { Trading212Download } from './trading212-download';
import { Trading212Events } from './trading212-events';

@Component({
  selector: 'app-trading212',
  imports: [AccountList, Columns, PageHeader, PricePending, RunHistory, Trading212Download, Trading212Events],
  template: `
    <app-page-header
      heading="Trading 212"
      icon="chart-infographic"
      subtitle="Účet Invest se stahuje automaticky"
      [subpage]="true"
    />
    <app-price-pending #prices />
    <app-columns>
      <app-trading212-download
        #download
        main
        (downloaded)="runs.reload(); prices.refresh(); accounts.reload(); events.reload()"
      />
      <app-account-list
        #accounts
        side
        platform="Trading212"
        [renamable]="false"
        (changed)="download.reload(); runs.reload(); prices.refresh(); events.reload()"
      />
    </app-columns>
    <app-trading212-events #events (changed)="prices.refresh()" />
    <app-run-history #runs [sources]="sources" [automatic]="true" />
  `,
  styleUrl: '../page.css',
})
export class Trading212 {
  protected readonly sources = [DataSource.Trading212];
}
