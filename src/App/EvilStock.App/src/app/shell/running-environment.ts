import { Injectable, computed } from '@angular/core';
import { getEnvironmentResource } from '../api/generated/environment/environment.resource';

/** The environment the application runs in, read once; the panel and the top bar share it. */
@Injectable({ providedIn: 'root' })
export class RunningEnvironment {
  private readonly resource = getEnvironmentResource();

  /** The name of an environment other than production; none in production and until read. */
  readonly warning = computed(() => {
    const environment = this.resource.hasValue() ? this.resource.value() : undefined;
    return environment && !environment.isProduction ? environment.name : undefined;
  });
}
