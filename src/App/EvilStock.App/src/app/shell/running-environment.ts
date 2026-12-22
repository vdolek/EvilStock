import { Injectable, computed, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { getEnvironmentResource } from '../api/generated/environment/environment.resource';

/** The environment the application runs in, read until it succeeds once; the panel and the top bar share it. */
@Injectable({ providedIn: 'root' })
export class RunningEnvironment {
  private readonly resource = getEnvironmentResource();

  /** The name of an environment other than production; none in production and until read. */
  readonly warning = computed(() => {
    const environment = this.resource.hasValue() ? this.resource.value() : undefined;
    return environment && !environment.isProduction ? environment.name : undefined;
  });

  constructor() {
    // A failed read would pass for production, so the next page reads again.
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationEnd && this.resource.error() !== undefined),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.resource.reload());
  }
}
