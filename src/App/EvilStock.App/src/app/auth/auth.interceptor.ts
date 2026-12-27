import { HttpErrorResponse, HttpEvent, HttpHandlerFn, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable, catchError, switchMap, throwError } from 'rxjs';
import { Session } from './session';

const ownPaths = ['/api/auth/login', '/api/auth/refresh', '/api/auth/logout'];

/** Stays on its page when the session is gone, which has to say that the other devices may still be signed in. */
const signOutEverywherePath = '/api/auth/logout-everywhere';

const isUnauthorized = (error: unknown): error is HttpErrorResponse =>
  error instanceof HttpErrorResponse && error.status === 401;

/**
 * Answers a 401 of the API by refreshing the session and repeating the request. A refresh another tab won first
 * gets one more round, as its new cookie may arrive only after the repeat; a session that is gone opens sign-in.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/') || ownPaths.includes(request.url)) return next(request);

  return send(request, next, inject(Session), 2);
};

function send(
  request: Parameters<HttpInterceptorFn>[0],
  next: HttpHandlerFn,
  session: Session,
  refreshes: number,
): Observable<HttpEvent<unknown>> {
  return next(request).pipe(
    catchError((error: unknown) => {
      if (!isUnauthorized(error)) return throwError(() => error);

      if (refreshes === 0) {
        end(request.url, session);
        return throwError(() => error);
      }

      return session.refresh().pipe(
        switchMap((outcome) => {
          if (outcome === 'signed-out') {
            end(request.url, session);
            return throwError(() => error);
          }

          return send(request, next, session, outcome === 'superseded' ? refreshes - 1 : 0);
        }),
      );
    }),
  );
}

function end(url: string, session: Session): void {
  if (url !== signOutEverywherePath) session.expired();
}
