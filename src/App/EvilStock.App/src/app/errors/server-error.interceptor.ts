import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { tap } from 'rxjs';
import { UnexpectedErrors } from './unexpected-errors';

/** Reports a 5xx of the API; the request fails on as before, so the page keeps its own message. */
export const serverErrorInterceptor: HttpInterceptorFn = (request, next) => {
  const errors = inject(UnexpectedErrors);

  return next(request).pipe(
    tap({
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status >= 500 && error.status < 600)
          errors.serverFailed(request.method, request.url, error);
      },
    }),
  );
};
