import { Component, inject } from '@angular/core';
import { SignOut } from '../../auth/sign-out';
import { settingsPages } from '../../shell/navigation';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { LinkList } from '../../ui/link-list/link-list';
import { PageHeader } from '../../ui/page-header/page-header';
import { PrivateMode } from '../../ui/private/private-mode';
import { Switch } from '../../ui/switch/switch';

@Component({
  selector: 'app-settings',
  imports: [Button, Card, LinkList, PageHeader, Switch],
  template: `
    <app-page-header heading="Nastavení" icon="settings" subtitle="Štítky, připojení, adresy peněženky a účet" />
    <app-link-list label="Nastavení" [items]="pages" />
    <app-card>
      <app-switch
        class="private-setting"
        hint="Rozmaže částky, množství mincí a kusy akcií; procenta zůstanou. Pamatuje si ho toto zařízení."
        [(checked)]="privateMode.on"
        ><strong>Soukromý režim</strong></app-switch
      >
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
  `,
  styleUrls: ['../page.css', './settings.css'],
})
export class Settings {
  protected readonly pages = settingsPages;
  protected readonly signOut = inject(SignOut);
  protected readonly privateMode = inject(PrivateMode);
}
