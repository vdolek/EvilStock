import { Benchmark } from '../../api/generated/model';

/** A benchmark as the address names it. */
export type BenchmarkKey = 'sp500' | 'world' | 'acwi' | 'nasdaq100' | 'bitcoin' | 'inflation' | 'savings';

export interface BenchmarkInfo {
  key: BenchmarkKey;
  benchmark: Benchmark;
  name: string;
  /** The name in a narrow legend. */
  shortName: string;
  /** What the values come from. */
  source: string;
  /** The class of its colour, which sets `--tone-color`. */
  tone: string;
}

/** The benchmarks in the order of their chips. */
export const benchmarkInfos: readonly BenchmarkInfo[] = [
  {
    key: 'sp500',
    benchmark: Benchmark.Sp500,
    name: 'S&P 500',
    shortName: 'S&P 500',
    source: 'iShares Core S&P 500 UCITS ETF (Acc) · SXR8 · EUR',
    tone: 'part-1',
  },
  {
    key: 'world',
    benchmark: Benchmark.MsciWorld,
    name: 'MSCI World',
    shortName: 'World',
    source: 'iShares Core MSCI World UCITS ETF (Acc) · IWDA · EUR',
    tone: 'part-3',
  },
  {
    key: 'acwi',
    benchmark: Benchmark.MsciAcwi,
    name: 'MSCI ACWI',
    shortName: 'ACWI',
    source: 'iShares MSCI ACWI UCITS ETF (Acc) · IUSQ · EUR',
    tone: 'part-6',
  },
  {
    key: 'nasdaq100',
    benchmark: Benchmark.Nasdaq100,
    name: 'Nasdaq 100',
    shortName: 'Nasdaq',
    source: 'iShares Nasdaq 100 UCITS ETF (Acc) · SXRV · EUR',
    tone: 'part-2',
  },
  {
    key: 'bitcoin',
    benchmark: Benchmark.Bitcoin,
    name: 'Bitcoin',
    shortName: 'Bitcoin',
    source: 'BTC-EUR',
    tone: 'part-4',
  },
  {
    key: 'inflation',
    benchmark: Benchmark.CzechInflation,
    name: 'Inflace ČR',
    shortName: 'Inflace',
    source: 'index spotřebitelských cen ČSÚ, měsíčně',
    tone: 'part-8',
  },
  {
    key: 'savings',
    benchmark: Benchmark.SavingsAccount,
    name: 'Spořicí účet',
    shortName: 'Spořicí',
    source: '2T repo sazba ČNB, úročeno denně, bez daně',
    tone: 'part-5',
  },
];

/** The benchmarks without a choice in the address. */
export const defaultBenchmarks: readonly BenchmarkKey[] = ['sp500', 'world'];

/** The most benchmarks compared at once. */
export const maxBenchmarks = 3;

const byKey = new Map(benchmarkInfos.map((info) => [info.key, info]));
const byBenchmark = new Map(benchmarkInfos.map((info) => [info.benchmark, info]));

export function benchmarkInfo(key: BenchmarkKey): BenchmarkInfo {
  const info = byKey.get(key);
  if (!info) throw new Error(`Unknown benchmark ${key}`);
  return info;
}

export function infoOf(benchmark: Benchmark): BenchmarkInfo {
  const info = byBenchmark.get(benchmark);
  if (!info) throw new Error(`Unknown benchmark ${benchmark}`);
  return info;
}

/** The benchmarks of the address in the order of the chips, at most three; none without the parameter. */
export function readBenchmarks(param: string | null): readonly BenchmarkKey[] {
  if (param === null) return defaultBenchmarks;
  const named = new Set(param.split(','));
  return benchmarkInfos
    .filter((info) => named.has(info.key))
    .map((info) => info.key)
    .slice(0, maxBenchmarks);
}

/** The parameter of the chosen benchmarks; the default leaves it out, no benchmark is `none`. */
export function benchmarkParam(chosen: ReadonlySet<BenchmarkKey>): string | null {
  const keys = benchmarkInfos.filter((info) => chosen.has(info.key)).map((info) => info.key);
  if (keys.length === 0) return 'none';
  return keys.join(',') === defaultBenchmarks.join(',') ? null : keys.join(',');
}
