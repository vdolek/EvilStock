import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { Session } from './session';

const ownPaths = ['/api/auth/login', '/api/auth/refresh', '/api/auth/logout'];

/** Answers a 401 of the API by refreshing the session once and repeating the request. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/') || ownPaths.includes(request.url)) return next(request);

  const session = inject(Session);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse && error.status === 401)) return throwError(() => error);

      return session.refresh().pipe(
        switchMap((outcome) => {
          if (outcome !== 'signed-out') return next(request);

          session.expired();
          return throwError(() => error);
        }),
      );
    }),
  );
};
