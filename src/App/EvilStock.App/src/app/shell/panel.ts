import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Session } from '../auth/session';
import { SignOut } from '../auth/sign-out';
import { Button } from '../ui/button/button';
import { Icon } from '../ui/icon/icon';
import { PrivateMode } from '../ui/private/private-mode';
import { Switch } from '../ui/switch/switch';
import { importPages, settingsPages } from './navigation';

/** The desktop side panel: logo, navigation, the private mode, the signed-in user and the sign-out. */
@Component({
  selector: 'app-panel',
  imports: [Button, Icon, RouterLink, RouterLinkActive, Switch],
  templateUrl: './panel.html',
  styleUrl: './panel.css',
})
export class Panel {
  protected readonly session = inject(Session);
  protected readonly signOut = inject(SignOut);
  protected readonly privateMode = inject(PrivateMode);

  protected readonly importPages = importPages;
  protected readonly settingsPages = settingsPages;
}
