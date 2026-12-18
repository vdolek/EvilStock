import { Injectable, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Router } from '@angular/router';
import { map } from 'rxjs';
import type { GetAllocationParams } from '../../api/generated/model';
import { AllocationDimension } from '../../api/generated/model';
import { Selection } from '../../investments/selection';

/** What the value of the selection splits by, as the address names it. */
export type SplitBy = 'kind' | 'platform' | 'account' | 'tag' | 'portfolio' | 'asset';

export const splits: readonly SplitBy[] = ['kind', 'platform', 'account', 'tag', 'portfolio', 'asset'];

const dimensions: Record<SplitBy, AllocationDimension> = {
  kind: AllocationDimension.Kind,
  platform: AllocationDimension.Platform,
  account: AllocationDimension.Account,
  tag: AllocationDimension.Tag,
  portfolio: AllocationDimension.Portfolio,
  asset: AllocationDimension.Asset,
};

function readSplit(params: ParamMap): SplitBy {
  const by = params.get('by');
  return splits.find((known) => known === by) ?? 'kind';
}

/** What the allocation page splits by, which lives in its address beside the selection; the kind is the default. */
@Injectable()
export class AllocationState {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly selection = inject(Selection);

  readonly by = toSignal(this.route.queryParamMap.pipe(map(readSplit)), { requireSync: true });

  /** The allocation query, once the selection is known and the range valid. */
  readonly params = computed<GetAllocationParams | undefined>(
    () => {
      const params = this.selection.params();
      return params && { ...params, by: dimensions[this.by()] };
    },
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );

  chooseSplit(by: SplitBy): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { by: by === 'kind' ? null : by },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
}
