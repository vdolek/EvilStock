import { DOCUMENT, ViewportScroller } from '@angular/common';
import { Injectable, inject, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, NavigationStart, Router } from '@angular/router';

/** The navigation state of a link that returns to a page where it was left. */
export interface ReturnState {
  readonly scroll: number;
}

/** How long a return waits for the page to grow tall enough. */
const returnWait = 1000;

const pathOf = (url: string) => url.split(/[?#]/)[0];

/**
 * Back in the browser and a link with a return state scroll a page to where it was left, another page opens at the
 * top, and a change of the query alone keeps the place.
 */
@Injectable({ providedIn: 'root' })
export class PageScroll {
  private readonly router = inject(Router);
  private readonly scroller = inject(ViewportScroller);
  private readonly document = inject(DOCUMENT);
  /** Where each page was left, by path for a return link and by navigation for back in the browser. */
  private readonly byPath = new Map<string, number>();
  private readonly byNavigation = new Map<number, number>();
  private path = '';
  private navigationId = 0;
  private restoredId: number | undefined;
  private returnTop: number | undefined;

  constructor() {
    this.scroller.setHistoryScrollRestoration('manual');
    this.router.events.pipe(takeUntilDestroyed()).subscribe((event) => {
      if (event instanceof NavigationStart) this.leave(event);
      if (event instanceof NavigationEnd) this.arrive(event);
    });
  }

  /** The return state of a page: where it was left. */
  returnTo(path: string): ReturnState {
    return { scroll: this.byPath.get(path) ?? 0 };
  }

  private leave(event: NavigationStart): void {
    const top = this.scroller.getScrollPosition()[1];
    this.byPath.set(this.path, top);
    this.byNavigation.set(this.navigationId, top);
    this.restoredId = event.navigationTrigger === 'popstate' ? event.restoredState?.navigationId : undefined;
    const state = untracked(this.router.currentNavigation)?.extras.state as Partial<ReturnState> | undefined;
    this.returnTop = state?.scroll;
  }

  private arrive(event: NavigationEnd): void {
    const path = pathOf(event.urlAfterRedirects);
    const restored = this.restoredId === undefined ? undefined : this.byNavigation.get(this.restoredId);
    const top = restored ?? this.returnTop ?? (path === this.path ? undefined : 0);
    this.path = path;
    this.navigationId = event.id;
    if (top !== undefined)
      setTimeout(() => {
        this.scrollTo(top, performance.now());
      });
  }

  /** Scrolls once the page is tall enough, trying while its data renders. */
  private scrollTo(top: number, started: number): void {
    const view = this.document.documentElement;
    if (view.scrollHeight - view.clientHeight >= top || performance.now() - started > returnWait) {
      this.scroller.scrollToPosition([0, top]);
      return;
    }
    requestAnimationFrame(() => {
      this.scrollTo(top, started);
    });
  }
}
