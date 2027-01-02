import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  NavigationEnd,
  NavigationError,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
  isActive,
} from '@angular/router';
import { filter, map } from 'rxjs';
import { SignOut } from '../auth/sign-out';
import { Alert } from '../ui/alert/alert';
import { Badge } from '../ui/badge/badge';
import { Button } from '../ui/button/button';
import { Icon } from '../ui/icon/icon';
import { PrivateMode } from '../ui/private/private-mode';
import { PrivacyChoice, privacyChoices } from '../ui/private/privacy-choice';
import { Sheet } from '../ui/sheet/sheet';
import { BackTrail } from '../investments/back-trail';
import { InvestmentLinks, pageActive } from '../investments/investment-links';
import { SourceStatuses } from '../investments/source-statuses';
import { AppVersion } from './app-version';
import { NewVersion } from './new-version';
import { analysisPages, type PageData } from './navigation';
import { Panel } from './panel';
import { RunningEnvironment } from './running-environment';

@Component({
  selector: 'app-layout',
  imports: [
    Alert,
    AppVersion,
    Badge,
    Button,
    Icon,
    NewVersion,
    Panel,
    PrivacyChoice,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    Sheet,
  ],
  templateUrl: './layout.html',
  styleUrl: './layout.css',
})
export class Layout {
  protected readonly signOut = inject(SignOut);
  protected readonly environment = inject(RunningEnvironment);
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

  /** The address whose page did not load, until a navigation ends; a lazy page needs the network. */
  protected readonly failedUrl = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationError || event instanceof NavigationEnd),
      map((event) => (event instanceof NavigationError ? event.url : null)),
    ),
    { initialValue: null },
  );

  /** Přehled is shown, the only page with the version on a phone. */
  protected readonly onOverview = isActive('/', this.router, pageActive);

  /** The page a detail or an unknown address counts under in the mobile bar: where its back arrow leads. */
  protected readonly under = computed(() => {
    const page = this.page();
    if (page.notFound) return '/';
    return page.investment ? this.trail.origin() : undefined;
  });

  /** An analysis is shown, so the mobile bar's Analýzy is current. */
  protected readonly inAnalyses = computed(() => {
    const under = this.under();
    return this.page().back === '/analyses' || analysisPages.some((item) => item.link === under);
  });

  private readonly statuses = inject(SourceStatuses);

  /** What the mobile bar marks on Import. */
  protected readonly importMark = this.statuses.importMark;

  protected retry(url: string): void {
    void this.router.navigateByUrl(url);
  }

  private pageData(): PageData {
    let route = this.router.routerState.snapshot.root;
    while (route.firstChild) route = route.firstChild;
    return route.data;
  }
}
