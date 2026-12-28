import { Injectable, computed } from '@angular/core';
import { getVersionResource } from '../api/generated/version/version.resource';

/** The build of the application, asked for once. */
@Injectable({ providedIn: 'root' })
export class BuildInfo {
  private readonly resource = getVersionResource();

  readonly build = computed(() => (this.resource.hasValue() ? this.resource.value() : undefined));
}
