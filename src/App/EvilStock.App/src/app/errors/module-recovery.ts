import { inject, provideAppInitializer } from '@angular/core';
import { NavigationEnd, type NavigationError, Router } from '@angular/router';
import { filter } from 'rxjs';
import { isModuleLoadFailure } from './unexpected-errors';
import { PageLoad } from './page-load';

/** The handler of a navigation error: a page whose module did not load opens anew. */
export function recoverPage(error: NavigationError): void {
  if (isModuleLoadFailure(error.error)) inject(PageLoad).recover(error.url, error.url);
}

/** A page that opened may be recovered again after a later deployment. */
export const provideModuleRecovery = () =>
  provideAppInitializer(() => {
    const pageLoad = inject(PageLoad);
    inject(Router)
      .events.pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe((event) => {
        pageLoad.loaded(event.urlAfterRedirects);
      });
  });
