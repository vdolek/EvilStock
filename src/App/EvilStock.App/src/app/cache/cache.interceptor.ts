import { HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { concat, filter, finalize, of, tap } from 'rxjs';
import { ApiCache, isFreshRead } from './api-cache';

/**
 * Answers a read of the API at once with its last response and then with the fresh one, unless it is the same; a
 * write forgets every response, and a fresh read only stores its answer.
 */
export const cacheInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/') || request.url.startsWith('/api/auth/')) return next(request);

  const cache = inject(ApiCache);

  if (request.method !== 'GET') {
    cache.clear();
    return next(request).pipe(
      finalize(() => {
        cache.clear();
      }),
    );
  }

  if (request.responseType !== 'json') return next(request);

  const key = request.urlWithParams;
  const generation = cache.generation;
  const cached = isFreshRead(request.context) ? undefined : cache.get(key);
  const fresh = next(request).pipe(
    tap((event) => {
      if (event instanceof HttpResponse) cache.set(key, event, generation);
    }),
    filter(
      (event) =>
        !(cached && event instanceof HttpResponse && JSON.stringify(event.body) === JSON.stringify(cached.body)),
    ),
  );

  return cached ? concat(of(cached), fresh) : fresh;
};
