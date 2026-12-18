import { Component } from '@angular/core';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { importCrumbs } from './crumbs';
import { EmployeeShares } from './employee-shares';
import { PricePending } from './price-pending';

@Component({
  selector: 'app-shares',
  imports: [Columns, EmployeeShares, PageHeader, PricePending],
  template: `
    <app-page-header
      heading="Zaměstnanecké akcie"
      icon="briefcase"
      subtitle="Akcie zaměstnavatele se zapisují ručně"
      [crumbs]="crumbs"
    >
      <app-price-pending #prices />
    </app-page-header>
    <app-columns>
      <app-employee-shares main (changed)="prices.refresh()" />
    </app-columns>
  `,
  styleUrl: '../page.css',
})
export class Shares {
  protected readonly crumbs = importCrumbs;
}
