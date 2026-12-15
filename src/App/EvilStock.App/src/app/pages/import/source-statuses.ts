import { Injectable, computed, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { distinctUntilChanged, filter, map } from 'rxjs';
import { listSourceStatusesResource } from '../../api/generated';
import type { ImportPage } from '../../api/generated/model';
import { pragueDay } from '../overview/period';
import { SourceState, sourceState } from './source-state';

/** The state of every source, read again when the page changes; the panel and the status page share it. */
@Injectable({ providedIn: 'root' })
export class SourceStatuses {
  readonly resource = listSourceStatusesResource();
  readonly statuses = computed(() => (this.resource.hasValue() ? this.resource.value() : []));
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
        this.resource.reload();
      });
  }
}
