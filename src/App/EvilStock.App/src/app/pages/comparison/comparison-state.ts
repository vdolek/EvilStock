import { Injectable, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import type { GetBenchmarkComparisonParams } from '../../api/generated/model';
import { Selection } from '../../investments/selection';
import { BenchmarkKey, benchmarkInfo, benchmarkParam, readBenchmarks } from './benchmarks';

/** The benchmarks of the comparison page, which live in its address beside the selection. */
@Injectable()
export class ComparisonState {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly selection = inject(Selection);

  readonly benchmarks = toSignal(
    this.route.queryParamMap.pipe(map((params) => readBenchmarks(params.get('benchmarks')))),
    {
      requireSync: true,
    },
  );
  readonly chosen = computed<ReadonlySet<BenchmarkKey>>(() => new Set(this.benchmarks()));

  /** The comparison query, once the selection is known and the range valid. */
  readonly params = computed<GetBenchmarkComparisonParams | undefined>(
    () => {
      const params = this.selection.params();
      return params && { ...params, benchmarks: this.benchmarks().map((key) => benchmarkInfo(key).benchmark) };
    },
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );

  choose(chosen: ReadonlySet<BenchmarkKey>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { benchmarks: benchmarkParam(chosen) },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
}
