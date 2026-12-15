import { Component } from '@angular/core';
import { PageHeader } from '../../ui/page-header/page-header';
import { settingsCrumbs } from './crumbs';
import { Tags } from './tags';

@Component({
  selector: 'app-tag-settings',
  imports: [PageHeader, Tags],
  template: `
    <app-page-header
      heading="Štítky"
      icon="tags"
      subtitle="Štítky seskupují portfolia ve filtru a tabulce Přehledu"
      [crumbs]="crumbs"
    />
    <app-tags />
  `,
  styleUrl: '../page.css',
})
export class TagSettings {
  protected readonly crumbs = settingsCrumbs;
}
