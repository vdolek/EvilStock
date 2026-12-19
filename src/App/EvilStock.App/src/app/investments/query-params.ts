import type { Signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import type { ActivatedRoute, ParamMap, Params, Router } from '@angular/router';
import { map } from 'rxjs';

/** What `read` takes from the address's query parameters, as a signal; call in an injection context. */
export function queryParam<T>(route: ActivatedRoute, read: (params: ParamMap) => T): Signal<T> {
  return toSignal(route.queryParamMap.pipe(map(read)), { requireSync: true });
}

/** Merges the parameters into the address in place of the current entry; `null` removes one. */
export function updateQuery(router: Router, route: ActivatedRoute, queryParams: Params): Promise<boolean> {
  return router.navigate([], { relativeTo: route, queryParams, queryParamsHandling: 'merge', replaceUrl: true });
}

/** Two queries are the same when their JSON is, so an equal query does not load again. */
export function sameJson(a: unknown, b: unknown): boolean {
  return JSON.stringify(a) === JSON.stringify(b);
}
