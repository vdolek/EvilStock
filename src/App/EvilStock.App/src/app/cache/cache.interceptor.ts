import { HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { EMPTY, catchError, concat, filter, finalize, of } from 'rxjs';
import { ApiCache, isFreshRead } from './api-cache';

/**
 * Answers a read of the API at once with its last response and then with the fresh one, unless it is the same or
 * fails; a write forgets every response, and a fresh read only stores its answer.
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
    filter((event) => {
      if (!(event instanceof HttpResponse)) return true;
      const json = JSON.stringify(event.body);
      cache.set(key, { response: event, json }, generation);
      return json !== cached?.json;
    }),
  );

  // A failed fresh read leaves the page on the stored response; without one the failure shows.
  return cached ? concat(of(cached.response), fresh.pipe(catchError(() => EMPTY))) : fresh;
};
