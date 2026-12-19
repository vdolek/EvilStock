import { ViewportScroller } from '@angular/common';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { PageScroll } from './page-scroll';

@Component({ template: '' })
class Blank {}

function setup() {
  let top = 0;
  const scrolls: number[] = [];
  const scroller: Partial<ViewportScroller> = {
    getScrollPosition: () => [0, top],
    scrollToPosition: ([, y]) => {
      top = y;
      scrolls.push(y);
    },
    setOffset: () => undefined,
    scrollToAnchor: () => undefined,
    setHistoryScrollRestoration: () => undefined,
  };
  TestBed.configureTestingModule({
    providers: [provideRouter([{ path: '**', component: Blank }]), { provide: ViewportScroller, useValue: scroller }],
  });
  TestBed.inject(PageScroll);
  const router = TestBed.inject(Router);
  const settle = () => new Promise((resolve) => setTimeout(resolve, 50));
  return {
    scrolls,
    scrollTo: (y: number) => {
      top = y;
    },
    visit: async (url: string, state?: object) => {
      await router.navigateByUrl(url, { state });
      await settle();
    },
  };
}

describe('PageScroll', () => {
  it('opens another page at the top and keeps the place when only the query changes', async () => {
    const { scrolls, scrollTo, visit } = setup();
    await visit('/');
    scrolls.length = 0;

    scrollTo(800);
    await visit('/?period=year');
    expect(scrolls).toEqual([]);

    await visit('/transactions');
    expect(scrolls).toEqual([0]);
  });

  it('returns a page to where it was left', async () => {
    const { scrolls, scrollTo, visit } = setup();
    await visit('/');
    scrollTo(800);
    await visit('/tags/penze');
    scrolls.length = 0;

    await visit('/', TestBed.inject(PageScroll).returnTo('/'));

    await vi.waitFor(
      () => {
        expect(scrolls).toEqual([800]);
      },
      { timeout: 3000 },
    );
  });

  it('holds the place while the page above it changes its height', async () => {
    const { scrolls, scrollTo, visit } = setup();
    const view = document.documentElement;
    Object.defineProperty(view, 'scrollHeight', { configurable: true, value: 5000 });
    try {
      await visit('/');
      scrollTo(800);
      await visit('/tags/penze');
      scrolls.length = 0;

      await visit('/', TestBed.inject(PageScroll).returnTo('/'));
      await vi.waitFor(() => {
        expect(scrolls).toEqual([800]);
      });
      scrollTo(625);

      await vi.waitFor(() => {
        expect(scrolls).toEqual([800, 800]);
      });
    } finally {
      Reflect.deleteProperty(view, 'scrollHeight');
    }
  });

  it('leaves the place to the user once they scroll', async () => {
    const { scrolls, scrollTo, visit } = setup();
    await visit('/');
    scrollTo(800);
    await visit('/tags/penze');
    scrolls.length = 0;

    await visit('/', TestBed.inject(PageScroll).returnTo('/'));
    document.dispatchEvent(new Event('wheel'));
    await new Promise((resolve) => setTimeout(resolve, 1200));

    expect(scrolls).toEqual([]);
  });
});
