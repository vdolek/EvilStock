import { Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { distinctUntilChanged, filter, map } from 'rxjs';
import { listSourceStatusesResource, listUnpairedTransfersResource } from '../../api/generated';
import type { ImportPage } from '../../api/generated/model';
import { pragueDay } from '../overview/period';
import { SourceState, sourceState } from './source-state';

/**
 * The state of every source and the count of unpaired transfers, read again when the page changes; the panel and the
 * status page share them.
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

  constructor() {
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationEnd),
        map((event) => event.urlAfterRedirects.split(/[?#]/)[0]),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        this.reload();
      });
  }

  reload(): void {
    this.resource.reload();
    this.unpaired.reload();
  }
}
