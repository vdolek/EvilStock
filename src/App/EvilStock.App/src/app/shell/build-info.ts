import { Injectable, computed, linkedSignal } from '@angular/core';
import type { VersionItem } from '../api/generated/model';
import { getVersionResource } from '../api/generated/version/version.resource';

const identity = (build: VersionItem): string => `${build.version} ${build.commit ?? ''} ${build.builtAt ?? ''}`;

/** The build that runs in this window and whether the server answers with another one. */
@Injectable({ providedIn: 'root' })
export class BuildInfo {
  private readonly resource = getVersionResource();

  private readonly served = computed(() => (this.resource.hasValue() ? this.resource.value() : undefined));

  /** The first answer: the build the loaded application came with. */
  readonly build = linkedSignal<VersionItem | undefined, VersionItem | undefined>({
    source: this.served,
    computation: (served, previous) => previous?.value ?? served,
  });

  readonly outdated = computed(() => {
    const build = this.build();
    const served = this.served();
    return !!build && !!served && identity(build) !== identity(served);
  });

  check(): void {
    this.resource.reload();
  }
}
