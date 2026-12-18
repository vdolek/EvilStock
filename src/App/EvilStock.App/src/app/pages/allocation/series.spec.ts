import type { AllocationItem } from '../../api/generated/model';
import type { PartRow } from './parts';
import { partSeries } from './series';

const row = (name: string, tone: string): PartRow => ({
  key: name,
  name,
  detail: '',
  value: 0,
  share: 0,
  tone,
});

function item(changes: Partial<AllocationItem>): AllocationItem {
  return {
    from: '2026-01-01',
    to: '2026-01-02',
    total: 0,
    parts: [],
    days: ['2026-01-01', '2026-01-02'],
    totals: [100, 200],
    assetsWithoutPrice: [],
    ...changes,
  };
}

describe('partSeries', () => {
  it('shares the sum of the positive parts of the day with Ostatní last', () => {
    const series = partSeries(
      item({
        parts: [
          { key: 'a', value: 150, values: [60, 150] },
          { key: 'b', value: -10, values: [-20, -10] },
        ],
        other: [20, 50],
      }),
      [row('A', 'part-1'), row('B', 'part-2')],
      false,
    );

    expect(series.map((part) => [part.name, part.tone, part.shares])).toEqual([
      ['A', 'part-1', [0.75, 0.75]],
      ['B', 'part-2', [0, 0]],
      ['Ostatní', 'part-other', [0.25, 0.25]],
    ]);
  });

  it('shares the value of the selection of the day between overlapping tags', () => {
    const series = partSeries(
      item({
        parts: [
          { key: 't1', value: 200, values: [80, 200] },
          { key: 't2', value: 100, values: [50, 100] },
        ],
      }),
      [row('T1', 'part-1'), row('T2', 'part-2')],
      true,
    );

    expect(series.map((part) => part.shares)).toEqual([
      [0.8, 1],
      [0.5, 0.5],
    ]);
  });
});
