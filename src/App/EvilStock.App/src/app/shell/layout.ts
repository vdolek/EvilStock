import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  type ActivatedRouteSnapshot,
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter, map } from 'rxjs';
import { Session } from '../auth/session';
import { SignOut } from '../auth/sign-out';
import { Alert } from '../ui/alert/alert';
import { Button } from '../ui/button/button';
import { Icon } from '../ui/icon/icon';
import { type PageData, importPages, settingsPages } from './navigation';

@Component({
  selector: 'app-layout',
  imports: [Alert, Button, Icon, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './layout.html',
  styleUrl: './layout.css',
})
export class Layout {
  protected readonly session = inject(Session);
  protected readonly signOut = inject(SignOut);
  private readonly router = inject(Router);

  protected readonly importPages = importPages;
  protected readonly settingsPages = settingsPages;

  /** The data of the page shown: the back arrow of the top bar and the width of the content. */
  protected readonly page = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.pageData()),
    ),
    { initialValue: this.pageData() },
  );

  private pageData(): PageData {
    let route: ActivatedRouteSnapshot = this.router.routerState.snapshot.root;
    while (route.firstChild) route = route.firstChild;
    return route.data;
  }
}
