import { Component, inject } from '@angular/core';
import { SignOut } from '../../auth/sign-out';
import { AppVersion } from '../../shell/app-version';
import { settingsPages } from '../../shell/navigation';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { LinkList } from '../../ui/link-list/link-list';
import { PageHeader } from '../../ui/page-header/page-header';
import { PrivacyChoice } from '../../ui/private/privacy-choice';

@Component({
  selector: 'app-settings',
  imports: [AppVersion, Button, Card, LinkList, PageHeader, PrivacyChoice],
  template: `
    <app-page-header heading="Nastavení" icon="settings" subtitle="Štítky, připojení, adresy peněženky a účet" />
    <app-link-list label="Nastavení" [items]="pages" />
    <app-card>
      <div class="private-setting">
        <strong>Soukromý režim</strong>
        <app-privacy-choice [hint]="true" />
      </div>
    </app-card>
    <button
      appButton
      class="sign-out"
      type="button"
      icon="logout-2"
      [busy]="signOut.busy()"
      [disabled]="signOut.busy()"
      (click)="signOut.run()"
    >
      Odhlásit
    </button>
    <app-version />
  `,
  styleUrls: ['../page.css', './settings.css'],
})
export class Settings {
  protected readonly pages = settingsPages;
  protected readonly signOut = inject(SignOut);
}
