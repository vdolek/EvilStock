import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Session } from '../auth/session';
import { SignOut } from '../auth/sign-out';
import { Button } from '../ui/button/button';
import { Icon } from '../ui/icon/icon';
import { importPages, settingsPages } from './navigation';

/** The desktop side panel: logo, navigation, the signed-in user and the sign-out. */
@Component({
  selector: 'app-panel',
  imports: [Button, Icon, RouterLink, RouterLinkActive],
  templateUrl: './panel.html',
  styleUrl: './panel.css',
})
export class Panel {
  protected readonly session = inject(Session);
  protected readonly signOut = inject(SignOut);

  protected readonly importPages = importPages;
  protected readonly settingsPages = settingsPages;
}
