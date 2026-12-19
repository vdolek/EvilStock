import { Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { distinctUntilChanged, filter, map } from 'rxjs';
import { listSourceStatusesResource, listUnpairedTransfersResource } from '../../api/generated';
import type { ImportPage } from '../../api/generated/model';
import { pragueDay } from '../../ui/calendar/day';
import { ApiCache } from '../../cache/api-cache';
import { SourceState, sourceState } from './source-state';

/** How long the state of the sources holds outside the pages of the import. */
const statusesFresh = 60_000;

/**
 * The state of every source, read again on the pages of the import and elsewhere after a write or when it is older than
 * a minute, and the count of unpaired transfers, read again on the pages of the import; the panel and the status page
 * share them.
 */
@Injectable({ providedIn: 'root' })
export class SourceStatuses {
  readonly resource = listSourceStatusesResource();
  readonly statuses = computed(() => (this.resource.hasValue() ? this.resource.value() : []));
  private readonly unpaired = listUnpairedTransfersResource(signal({ page: 1, pageSize: 1 }));
  /** Unknown until read. */
  readonly unpairedTransfers = computed(() => (this.unpaired.hasValue() ? this.unpaired.value().total : undefined));
  readonly states = computed(() => {
    const today = pragueDay(new Date());
    return new Map<ImportPage, SourceState>(this.statuses().map((status) => [status.page, sourceState(status, today)]));
  });

  private readonly cache = inject(ApiCache);
  private readAt = Date.now();
  private readGeneration = this.cache.generation;

  constructor() {
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationEnd),
        map((event) => event.urlAfterRedirects.split(/[?#]/)[0]),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe((path) => {
        const onImport = path.startsWith('/import');
        if (onImport || this.cache.generation !== this.readGeneration || Date.now() - this.readAt >= statusesFresh)
          this.readStatuses();
        if (onImport) this.unpaired.reload();
      });
  }

  reload(): void {
    this.readStatuses();
    this.unpaired.reload();
  }

  private readStatuses(): void {
    this.readAt = Date.now();
    this.readGeneration = this.cache.generation;
    this.resource.reload();
  }
}
