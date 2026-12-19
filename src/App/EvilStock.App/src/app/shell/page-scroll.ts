import { DOCUMENT, ViewportScroller } from '@angular/common';
import { Injectable, inject, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, NavigationStart, Router } from '@angular/router';

/** The navigation state of a link that returns to a page where it was left. */
export interface ReturnState {
  readonly scroll: number;
}

/** How long a return holds the page at its place while the page's data renders. */
const returnWait = 1000;

/** What the user does to scroll a page, which ends a return. */
const userScrolls = ['wheel', 'touchstart', 'keydown', 'pointerdown'];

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
  /** Counts navigations and the user's scrolls; either ends the hold of an earlier return. */
  private scrolling = 0;

  constructor() {
    this.scroller.setHistoryScrollRestoration('manual');
    for (const type of userScrolls)
      this.document.addEventListener(
        type,
        () => {
          this.scrolling++;
        },
        { passive: true, capture: true },
      );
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
    this.scrolling++;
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
    const returned = restored ?? this.returnTop;
    const top = returned ?? (path === this.path ? undefined : 0);
    this.path = path;
    this.navigationId = event.id;
    if (top === undefined) return;
    const scrolling = this.scrolling;
    setTimeout(() => {
      if (returned === undefined) this.scroller.scrollToPosition([0, top]);
      else this.scrollTo(top, scrolling, performance.now());
    });
  }

  /**
   * Scrolls once the page is tall enough and holds the place while its data renders, as content above it may change
   * its height; the user's own scroll or the next navigation ends it.
   */
  private scrollTo(top: number, scrolling: number, started: number): void {
    if (scrolling !== this.scrolling) return;
    const view = this.document.documentElement;
    const waited = performance.now() - started > returnWait;
    const tall = view.scrollHeight - view.clientHeight >= top;
    if ((tall || waited) && this.scroller.getScrollPosition()[1] !== top) this.scroller.scrollToPosition([0, top]);
    if (waited) return;
    requestAnimationFrame(() => {
      this.scrollTo(top, scrolling, started);
    });
  }
}
