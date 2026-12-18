import { Component } from '@angular/core';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { AccountList } from './account-list';
import { importCrumbs } from './crumbs';
import { EmployeeShares } from './employee-shares';
import { PricePending } from './price-pending';

@Component({
  selector: 'app-shares',
  imports: [AccountList, Columns, EmployeeShares, PageHeader, PricePending],
  template: `
    <app-page-header
      heading="Zaměstnanecké akcie"
      icon="briefcase"
      subtitle="Akcie zaměstnavatele se zapisují ručně"
      [crumbs]="crumbs"
    />
    <app-price-pending #prices />
    <app-columns>
      <app-employee-shares #shares main (changed)="prices.refresh(); accounts.reload()" />
      <app-account-list
        #accounts
        side
        platform="EmployeeShares"
        (changed)="shares.reloadAccounts(); prices.refresh()"
      />
    </app-columns>
  `,
  styleUrl: '../page.css',
})
export class Shares {
  protected readonly crumbs = importCrumbs;
}
