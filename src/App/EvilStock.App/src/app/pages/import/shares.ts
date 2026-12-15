import { Component } from '@angular/core';
import { Columns } from '../../ui/columns/columns';
import { PageHeader } from '../../ui/page-header/page-header';
import { importCrumbs } from './crumbs';
import { EmployeeShares } from './employee-shares';
import { PriceSources } from './price-sources';

@Component({
  selector: 'app-shares',
  imports: [Columns, EmployeeShares, PageHeader, PriceSources],
  template: `
    <app-page-header
      heading="Zaměstnanecké akcie"
      icon="briefcase"
      subtitle="Granty a přidělené akcie se zapisují ručně"
      [crumbs]="crumbs"
    />
    <app-columns>
      <app-employee-shares main (changed)="prices.refresh()" />
      <app-price-sources side #prices />
    </app-columns>
  `,
  styleUrl: '../page.css',
})
export class Shares {
  protected readonly crumbs = importCrumbs;
}
