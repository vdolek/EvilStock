import { Injectable, computed, signal } from '@angular/core';
import { getVersionResource } from '../api/generated/version/version.resource';

/** The build the application runs and whether its dialog is open; every version link shares the layout's dialog. */
@Injectable({ providedIn: 'root' })
export class BuildDetails {
  private readonly resource = getVersionResource();

  readonly build = computed(() => (this.resource.hasValue() ? this.resource.value() : undefined));
  readonly open = signal(false);
}
