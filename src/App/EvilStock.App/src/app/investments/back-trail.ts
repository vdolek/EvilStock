import { Location, ViewportScroller } from '@angular/common';
import { Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  type ActivatedRouteSnapshot,
  NavigationEnd,
  NavigationStart,
  type Params,
  Router,
  Scroll,
} from '@angular/router';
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
  /** The navigation state that scrolls the page back to where it was left. */
  readonly state: BackState;
}

interface BackState {
  readonly scroll: number;
}

/** The selection keys of a query, which the back link takes from the detail rather than from the page left. */
const selectionKeys: Params = { mode: null, tags: null, portfolios: null, period: null, from: null, to: null };

/**
 * The pages visited since the last page that is not a detail; the back arrow of a detail leads to the page before it
 * with the detail's selection and period, or to Přehled when the detail was opened from the address, and scrolls it
 * to where it was left.
 */
@Injectable({ providedIn: 'root' })
export class BackTrail {
  private readonly router = inject(Router);
  private readonly links = inject(InvestmentLinks);
  private readonly scroller = inject(ViewportScroller);
  private readonly location = inject(Location);
  private readonly trail = signal<readonly Visit[]>([]);
  private readonly scrolls = new Map<string, number>();

  readonly target = computed<BackTarget>(() => {
    const trail = this.trail();
    const previous = trail.length > 1 ? trail[trail.length - 2] : undefined;
    if (!previous)
      return { path: '/', queryParams: this.links.params(), label: 'Zpět na Přehled', state: { scroll: 0 } };
    return {
      path: previous.path,
      queryParams: { ...previous.query, ...selectionKeys, ...this.links.params() },
      label: previous.named ? `Zpět na ${previous.named}` : 'Zpět',
      state: { scroll: this.scrolls.get(previous.path) ?? 0 },
    };
  });

  constructor() {
    this.router.events.pipe(takeUntilDestroyed()).subscribe((event) => {
      if (event instanceof NavigationStart)
        this.scrolls.set(this.router.url.split(/[?#]/)[0], this.scroller.getScrollPosition()[1]);
      if (event instanceof NavigationEnd) this.visit();
      if (event instanceof Scroll && !event.position) this.restore();
    });
  }

  /** Scrolls a page the back arrow opened to where it was left, after the router scrolled it to the top. */
  private restore(): void {
    const state = this.location.getState() as Partial<BackState> | null;
    const scroll = state?.scroll;
    if (scroll)
      requestAnimationFrame(() => {
        this.scroller.scrollToPosition([0, scroll]);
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
