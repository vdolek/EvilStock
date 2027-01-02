import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter, withNavigationErrorHandler } from '@angular/router';
import { provideModuleRecovery, recoverPage } from './module-recovery';
import { PageLoad } from './page-load';

@Component({ template: '' })
class Blank {}

// Whether the module of /taxes is there; a deployment removes it.
let missing = true;

function setup() {
  const open = vi.spyOn(PageLoad.prototype, 'open').mockImplementation(() => undefined);
  TestBed.configureTestingModule({
    providers: [
      provideRouter(
        [
          { path: '', component: Blank },
          {
            path: 'taxes',
            loadComponent: () =>
              missing
                ? Promise.reject(new TypeError('Failed to fetch dynamically imported module'))
                : Promise.resolve(Blank),
          },
        ],
        withNavigationErrorHandler(recoverPage),
      ),
      provideModuleRecovery(),
    ],
  });
  const router = TestBed.inject(Router);
  const visit = (url: string) => router.navigateByUrl(url).catch(() => false);
  return { open, visit };
}

describe('module recovery', () => {
  beforeEach(() => {
    missing = true;
  });

  afterEach(() => {
    sessionStorage.clear();
    vi.restoreAllMocks();
  });

  it('opens the page anew once, so a file that stays missing does not loop', async () => {
    const { open, visit } = setup();

    await visit('/taxes?year=2026');
    await visit('/taxes?year=2026');

    expect(open).toHaveBeenCalledExactlyOnceWith('/taxes?year=2026');
  });

  it('opens it anew again after the page has opened', async () => {
    const { open, visit } = setup();
    await visit('/taxes');

    missing = false;
    await visit('/taxes');
    await visit('/');
    missing = true;

    const recovered = TestBed.inject(PageLoad);
    recovered.recover('/taxes', '/taxes');

    expect(open).toHaveBeenCalledTimes(2);
  });

  it('leaves the message on the page without a connection', async () => {
    vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(false);
    const { open, visit } = setup();

    await visit('/taxes');

    expect(open).not.toHaveBeenCalled();
  });
});
