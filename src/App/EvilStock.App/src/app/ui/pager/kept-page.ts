import { Signal, linkedSignal } from '@angular/core';

/** A resource of pages, as the generated client makes them. */
export interface PageResource<T> {
  hasValue(): boolean;
  value(): T | undefined;
  isLoading(): boolean;
}

/** The resource's page, the last one while the next one loads. */
export function keptPage<T>(resource: PageResource<T>): Signal<T | undefined> {
  return linkedSignal<{ value?: T; loading: boolean }, T | undefined>({
    source: () => ({ value: resource.hasValue() ? resource.value() : undefined, loading: resource.isLoading() }),
    computation: (source, previous) => source.value ?? (source.loading ? previous?.value : undefined),
  });
}
