import { Component } from '@angular/core';
import { importPages } from '../../shell/navigation';
import { LinkList } from '../../ui/link-list/link-list';
import { PageHeader } from '../../ui/page-header/page-header';

// The state of every source is deferred to the status page of the redesign.
@Component({
  selector: 'app-import',
  imports: [LinkList, PageHeader],
  template: `
    <app-page-header heading="Import" icon="database-import" subtitle="Zdroje dat a jejich nahrání a stažení" />
    <app-link-list label="Zdroje" [items]="pages" />
  `,
  styleUrl: '../page.css',
})
export class Import {
  protected readonly pages = importPages;
}
