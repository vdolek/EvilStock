import { Injectable, computed, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import type { GetBenchmarkComparisonParams } from '../../api/generated/model';
import { Selection } from '../../investments/selection';
import { BenchmarkKey, benchmarkInfo, benchmarkParam, readBenchmarks } from './benchmarks';
import { queryParam, sameJson, updateQuery } from '../../investments/query-params';

/** The benchmarks of the comparison page, which live in its address beside the selection. */
@Injectable()
export class ComparisonState {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly selection = inject(Selection);

  readonly benchmarks = queryParam(this.route, (params) => readBenchmarks(params.get('benchmarks')));
  readonly chosen = computed<ReadonlySet<BenchmarkKey>>(() => new Set(this.benchmarks()));

  /** The comparison query, once the selection is known and the range valid. */
  readonly params = computed<GetBenchmarkComparisonParams | undefined>(
    () => {
      const params = this.selection.params();
      return params && { ...params, benchmarks: this.benchmarks().map((key) => benchmarkInfo(key).benchmark) };
    },
    { equal: sameJson },
  );

  choose(chosen: ReadonlySet<BenchmarkKey>): void {
    void updateQuery(this.router, this.route, { benchmarks: benchmarkParam(chosen) });
  }
}
