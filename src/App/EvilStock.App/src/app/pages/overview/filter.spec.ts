import { convertToParamMap } from '@angular/router';
import { filterParams, readFilter } from './filter';

describe('readFilter', () => {
  it('reads the default from an empty query', () => {
    expect(readFilter(convertToParamMap({}))).toEqual({ period: 'start' });
  });

  it('reads an empty list as nothing checked', () => {
    expect(readFilter(convertToParamMap({ tags: '' })).tags).toEqual(new Set());
  });

  it('skips an unknown mode and period', () => {
    expect(readFilter(convertToParamMap({ mode: 'x', period: 'week' }))).toEqual({ period: 'start' });
  });

  it('reads back what filterParams writes', () => {
    const filter = {
      mode: 'portfolios' as const,
      portfolios: new Set(['a', 'b']),
      period: 'custom' as const,
      from: '2026-01-01',
      to: '2026-06-30',
    };
    const params = Object.fromEntries(Object.entries(filterParams(filter)).filter(([, value]) => value !== null));

    expect(readFilter(convertToParamMap(params))).toEqual(filter);
  });
});

describe('filterParams', () => {
  it('leaves every default and a day Od outside a custom period out', () => {
    expect(Object.values(filterParams({ period: 'start', from: '2026-01-01' })).every((value) => value === null)).toBe(
      true,
    );
  });
});
