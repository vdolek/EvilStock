import { registerLocaleData } from '@angular/common';
import localeCs from '@angular/common/locales/cs';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, ErrorHandler, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding, withNavigationErrorHandler } from '@angular/router';
import { routes } from './app.routes';
import { authInterceptor } from './auth/auth.interceptor';
import { cacheInterceptor } from './cache/cache.interceptor';
import { serverErrorInterceptor } from './errors/server-error.interceptor';
import { UnexpectedErrorHandler } from './errors/unexpected-error-handler';
import { provideModuleRecovery, recoverPage } from './errors/module-recovery';

registerLocaleData(localeCs);

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    { provide: ErrorHandler, useClass: UnexpectedErrorHandler },
    provideRouter(routes, withComponentInputBinding(), withNavigationErrorHandler(recoverPage)),
    provideModuleRecovery(),
    // The last one sees every response of the server, also one the cache answers over.
    provideHttpClient(withInterceptors([cacheInterceptor, authInterceptor, serverErrorInterceptor])),
    { provide: LOCALE_ID, useValue: 'cs' },
  ],
};
