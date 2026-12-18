import { Component, inject } from '@angular/core';
import { InvestmentLinks } from '../../investments/investment-links';
import { analysisPages } from '../../shell/navigation';
import { LinkList } from '../../ui/link-list/link-list';
import { PageHeader } from '../../ui/page-header/page-header';

/** The analyses of the selection, the page of the mobile bar's Analýzy. */
@Component({
  selector: 'app-analyses',
  imports: [LinkList, PageHeader],
  template: `
    <app-page-header heading="Analýzy" icon="chart-dots" subtitle="Alokace, projekce, srovnání a příjmy výběru" />
    <app-link-list label="Analýzy" [items]="pages" [queryParams]="links.params()" />
  `,
  styleUrl: '../page.css',
})
export class Analyses {
  protected readonly pages = analysisPages;
  protected readonly links = inject(InvestmentLinks);
}
