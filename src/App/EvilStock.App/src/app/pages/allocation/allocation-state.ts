import { Injectable, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Router } from '@angular/router';
import { map } from 'rxjs';
import type { GetAllocationParams } from '../../api/generated/model';
import { AllocationDimension } from '../../api/generated/model';
import { Selection } from '../../investments/selection';
import type { Unit } from './series';

/** What the value of the selection splits by, as the address names it. */
export type SplitBy = 'kind' | 'currency' | 'platform' | 'account' | 'tag' | 'portfolio' | 'asset';

export const splits: readonly SplitBy[] = ['kind', 'currency', 'platform', 'account', 'tag', 'portfolio', 'asset'];

const dimensions: Record<SplitBy, AllocationDimension> = {
  kind: AllocationDimension.Kind,
  currency: AllocationDimension.Currency,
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
  /** What the chart shows; the shares are the default. */
  readonly unit = toSignal(
    this.route.queryParamMap.pipe(map((params): Unit => (params.get('unit') === 'value' ? 'value' : 'share'))),
    { requireSync: true },
  );

  /** The key of the part the pointer or focus is on, drawn out in the list, the donut and the chart. */
  readonly active = signal<string | undefined>(undefined);

  /** The allocation query, once the selection is known and the range valid. */
  readonly params = computed<GetAllocationParams | undefined>(
    () => {
      const params = this.selection.params();
      return params && { ...params, by: dimensions[this.by()] };
    },
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );

  chooseSplit(by: SplitBy): void {
    this.update({ by: by === 'kind' ? null : by });
  }

  chooseUnit(unit: Unit): void {
    this.update({ unit: unit === 'share' ? null : unit });
  }

  private update(queryParams: Record<string, string | null>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams,
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
}
