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
import { SourceState, stateLabels } from '../pages/import/source-state';
import { SourceStatuses } from '../pages/import/source-statuses';
import { formatCount, plural } from '../ui/format';
import { analysisPages, type PageData } from './navigation';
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

  /** What the mobile bar marks on Import: the worst source state, else the transfers left to pair. */
  protected readonly importMark = computed<{ tone: SourceState; label: string } | undefined>(() => {
    const states = [...this.statuses.states().values()];
    const worst = (['failed', 'warning', 'stale'] as const).find((state) => states.includes(state));
    if (worst) return { tone: worst, label: stateLabels[worst].text };
    const unpaired = this.statuses.unpairedTransfers();
    if (!unpaired) return undefined;
    return {
      tone: 'warning',
      label: `${formatCount(unpaired)} ${plural(unpaired, 'nespárovaný přesun', 'nespárované přesuny', 'nespárovaných přesunů')}`,
    };
  });

  private pageData(): PageData {
    let route: ActivatedRouteSnapshot = this.router.routerState.snapshot.root;
    while (route.firstChild) route = route.firstChild;
    return route.data;
  }
}
