import { Injectable, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Params, Router } from '@angular/router';
import { map } from 'rxjs';
import type { GetProjectionParams } from '../../api/generated/model';
import { DepositMode } from '../../api/generated/model';
import { firstDay, isDay } from '../../investments/period';
import { Selection } from '../../investments/selection';
import type { DayRange } from '../../ui/calendar/day';
import { Horizon, horizonRange, horizons, latestEnd } from './horizon';

/** What the projection deposits each month after today. */
export type Deposits = 'none' | 'average' | 'trend';

/** The projection's own part of the address; a missing part is the default. */
interface ProjectionFilter {
  horizon: Horizon;
  /** The first day of a custom range; none starts at the first transaction. */
  since?: string;
  /** The last day of a custom range; none ends where the default preset does. */
  until?: string;
  deposits: Deposits;
}

const depositModes: Record<Deposits, DepositMode> = {
  none: DepositMode.None,
  average: DepositMode.Average,
  trend: DepositMode.Trend,
};

function readProjectionFilter(params: ParamMap): ProjectionFilter {
  const horizon = params.get('horizon');
  const deposits = params.get('deposits');
  const custom = horizon === 'custom';
  return {
    horizon: horizons.find((known) => known !== '10' && known === horizon) ?? '10',
    since: custom ? (params.get('since') ?? undefined) : undefined,
    until: custom ? (params.get('until') ?? undefined) : undefined,
    deposits: deposits === 'none' || deposits === 'trend' ? deposits : 'average',
  };
}

/** The query of the projection's part: a default leaves its parameter out. */
function projectionFilterParams(filter: ProjectionFilter): Params {
  const custom = filter.horizon === 'custom';
  return {
    horizon: filter.horizon === '10' ? null : filter.horizon,
    since: custom ? (filter.since ?? null) : null,
    until: custom ? (filter.until ?? null) : null,
    deposits: filter.deposits === 'average' ? null : filter.deposits,
  };
}

/** The range and the deposits of the projection page, which live in its address beside the selection. */
@Injectable()
export class ProjectionState {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly selection = inject(Selection);
  private readonly filter = toSignal(this.route.queryParamMap.pipe(map(readProjectionFilter)), { requireSync: true });
  private pending?: ProjectionFilter;

  readonly horizon = computed(() => this.filter().horizon);
  readonly deposits = computed(() => this.filter().deposits);
  /** The last day the range may reach. */
  readonly latest = computed(() => latestEnd(this.selection.today()));

  /** The range the projection asks for. */
  readonly range = computed(
    () => {
      const filter = this.filter();
      return horizonRange(filter.horizon, this.selection.today(), filter.since, filter.until);
    },
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );

  /** Why the custom range cannot be projected; every preset is valid. */
  readonly rangeError = computed(() => {
    if (this.horizon() !== 'custom') return undefined;
    const { from, to } = this.range();
    const today = this.selection.today();
    if (from !== undefined && (!isDay(from) || from < firstDay || from > today))
      return 'Zadejte začátek od 1. 1. 2000 nejpozději dnes.';
    if (!isDay(to) || to <= today) return 'Konec období musí být po dnešku.';
    return to > this.latest() ? 'Konec období může být nejvýš 30 let od dneška.' : undefined;
  });

  /** The projection query, once the selection is known and the range valid. */
  readonly params = computed<GetProjectionParams | undefined>(
    () => {
      const portfolios = this.selection.portfolioParams();
      if (!portfolios || this.rangeError()) return undefined;
      return { ...portfolios, ...this.range(), deposits: depositModes[this.deposits()] };
    },
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );

  /** A custom range starts as the range shown, from the first transaction to the end of the preset before it. */
  chooseHorizon(horizon: Horizon): void {
    const filter = this.pending ?? this.filter();
    if (horizon !== 'custom') {
      this.update({ horizon, since: undefined, until: undefined });
      return;
    }
    if (filter.horizon !== 'custom') this.update({ horizon, since: undefined, until: this.range().to });
  }

  chooseRange(range: DayRange): void {
    this.update({ horizon: 'custom', since: range.from, until: range.to });
  }

  chooseDeposits(deposits: Deposits): void {
    this.update({ deposits });
  }

  /** A change made before the address took the previous one builds on it. */
  private update(changes: Partial<ProjectionFilter>): void {
    const next = { ...(this.pending ?? this.filter()), ...changes };
    this.pending = next;
    void this.router
      .navigate([], {
        relativeTo: this.route,
        queryParams: projectionFilterParams(next),
        queryParamsHandling: 'merge',
        replaceUrl: true,
      })
      .finally(() => {
        if (this.pending === next) this.pending = undefined;
      });
  }
}
