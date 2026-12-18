import { Component, computed, inject, signal } from '@angular/core';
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
import { SignOut } from '../auth/sign-out';
import { Alert } from '../ui/alert/alert';
import { Button } from '../ui/button/button';
import { Icon } from '../ui/icon/icon';
import { PrivateMode } from '../ui/private/private-mode';
import { PrivacyChoice, privacyChoices } from '../ui/private/privacy-choice';
import { Sheet } from '../ui/sheet/sheet';
import { BackTrail } from '../investments/back-trail';
import { InvestmentLinks, pageActive } from '../investments/investment-links';
import { type PageData } from './navigation';
import { Panel } from './panel';

@Component({
  selector: 'app-layout',
  imports: [Alert, Button, Icon, Panel, PrivacyChoice, RouterLink, RouterLinkActive, RouterOutlet, Sheet],
  templateUrl: './layout.html',
  styleUrl: './layout.css',
})
export class Layout {
  protected readonly signOut = inject(SignOut);
  protected readonly privateMode = inject(PrivateMode);
  protected readonly privacy = computed(() => privacyChoices[this.privateMode.mode()]);
  protected readonly privacyOpen = signal(false);
  protected readonly links = inject(InvestmentLinks);
  protected readonly trail = inject(BackTrail);
  protected readonly pageActive = pageActive;
  private readonly router = inject(Router);

  /** The data of the page shown: the back arrow of the top bar and the width of the content. */
  protected readonly page = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.pageData()),
    ),
    { initialValue: this.pageData() },
  );

  /** An analysis is shown, so the mobile bar's Analýzy is current. */
  protected readonly inAnalyses = computed(() => this.page().back === '/analyses');

  private pageData(): PageData {
    let route: ActivatedRouteSnapshot = this.router.routerState.snapshot.root;
    while (route.firstChild) route = route.firstChild;
    return route.data;
  }
}
