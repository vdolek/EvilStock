import { Injectable, Signal, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Router } from '@angular/router';
import { map } from 'rxjs';
import type { GetIncomeParams } from '../../api/generated/model';
import { IncomeKind } from '../../api/generated/model';
import { Selection } from '../../investments/selection';

/** The rows of the table by kind, as the address names them; all of them by default. */
export type KindFilter = 'all' | 'dividends' | 'interest' | 'staking';

export const kindFilters: Record<Exclude<KindFilter, 'all'>, IncomeKind> = {
  dividends: IncomeKind.Dividend,
  interest: IncomeKind.Interest,
  staking: IncomeKind.Staking,
};

function readKind(params: ParamMap): KindFilter {
  const kind = params.get('kind');
  return kind === 'dividends' || kind === 'interest' || kind === 'staking' ? kind : 'all';
}

/** The kind the income page's table shows, which lives in its address beside the selection. */
@Injectable()
export class IncomeState {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly selection = inject(Selection);

  readonly kind = toSignal(this.route.queryParamMap.pipe(map(readKind)), { requireSync: true });

  /** The income query, once the selection is known and the range valid. */
  readonly params: Signal<GetIncomeParams | undefined> = this.selection.params;

  chooseKind(kind: KindFilter): void {
    this.update({ kind: kind === 'all' ? null : kind });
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
