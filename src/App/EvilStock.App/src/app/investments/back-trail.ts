import { Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { type ActivatedRouteSnapshot, NavigationEnd, type Params, Router } from '@angular/router';
import { filter } from 'rxjs';
import type { PageData } from '../shell/navigation';
import { InvestmentLinks } from './investment-links';

interface Visit {
  readonly path: string;
  readonly query: Params;
  readonly named?: string;
}

/** Where the back arrow of an investment detail leads. */
export interface BackTarget {
  readonly path: string;
  readonly queryParams: Params;
  readonly label: string;
}

/** The selection keys of a query, which the back link takes from the detail rather than from the page left. */
const selectionKeys: Params = { mode: null, tags: null, portfolios: null, period: null, from: null, to: null };

/**
 * The pages visited since the last page that is not a detail; the back arrow of a detail leads to the page before it
 * with the detail's selection and period, or to Přehled when the detail was opened from the address.
 */
@Injectable({ providedIn: 'root' })
export class BackTrail {
  private readonly router = inject(Router);
  private readonly links = inject(InvestmentLinks);
  private readonly trail = signal<readonly Visit[]>([]);

  readonly target = computed<BackTarget>(() => {
    const trail = this.trail();
    const previous = trail.length > 1 ? trail[trail.length - 2] : undefined;
    if (!previous) return { path: '/', queryParams: this.links.params(), label: 'Zpět na Přehled' };
    return {
      path: previous.path,
      queryParams: { ...previous.query, ...selectionKeys, ...this.links.params() },
      label: previous.named ? `Zpět na ${previous.named}` : 'Zpět',
    };
  });

  constructor() {
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        this.visit();
      });
  }

  private visit(): void {
    let route: ActivatedRouteSnapshot = this.router.routerState.snapshot.root;
    while (route.firstChild) route = route.firstChild;
    const data: PageData = route.data;
    const url = this.router.url;
    const visit: Visit = {
      path: url.split(/[?#]/)[0],
      query: this.router.parseUrl(url).queryParams,
      named: data.named,
    };
    this.trail.update((trail) => {
      if (!data.investment) return [visit];
      const seen = trail.findIndex((item) => item.path === visit.path);
      return seen < 0 ? [...trail, visit] : [...trail.slice(0, seen), visit];
    });
  }
}
