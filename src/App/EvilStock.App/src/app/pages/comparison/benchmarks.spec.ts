import { benchmarkParam, readBenchmarks } from './benchmarks';

describe('readBenchmarks', () => {
  it('takes the default without the parameter and none from an empty choice', () => {
    expect(readBenchmarks(null)).toEqual(['sp500', 'world']);
    expect(readBenchmarks('none')).toEqual([]);
  });

  it('keeps the known benchmarks in the order of the chips, at most three', () => {
    expect(readBenchmarks('savings,gold,sp500')).toEqual(['sp500', 'savings']);
    expect(readBenchmarks('savings,inflation,bitcoin,sp500')).toEqual(['sp500', 'bitcoin', 'inflation']);
  });
});

describe('benchmarkParam', () => {
  it('leaves the default out and names no benchmark none', () => {
    expect(benchmarkParam(new Set(['world', 'sp500']))).toBeNull();
    expect(benchmarkParam(new Set())).toBe('none');
    expect(benchmarkParam(new Set(['savings', 'sp500']))).toBe('sp500,savings');
  });
});
