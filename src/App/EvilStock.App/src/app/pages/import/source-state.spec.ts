import type { ImportRunItem, SourceStatusItem } from '../../api/generated/model';
import { sourceState } from './source-state';

const today = '2026-12-15';

const run: ImportRunItem = {
  id: 'run',
  source: 'Portu',
  accountId: 'account',
  accountName: 'Klasický',
  started: '2026-12-15T08:00:00Z',
  finished: '2026-12-15T08:00:05Z',
  outcome: 'Succeeded',
  newRows: 3,
  error: null,
  warnings: [],
  deleted: null,
  deletable: false,
};

function status(changes: Partial<SourceStatusItem>): SourceStatusItem {
  return { page: 'Portu', accounts: ['Klasický'], lastRun: run, dataAsOf: today, canDownload: false, ...changes };
}

describe('sourceState', () => {
  it('puts a failed last run before stale data', () => {
    expect(sourceState(status({ lastRun: { ...run, outcome: 'Failed' }, dataAsOf: '2026-11-01' }), today)).toBe(
      'failed',
    );
  });

  it('calls data more than seven days old stale', () => {
    expect(sourceState(status({ dataAsOf: '2026-12-08' }), today)).toBe('ok');
    expect(sourceState(status({ dataAsOf: '2026-12-07' }), today)).toBe('stale');
  });

  it('ignores the outcome of a deleted run', () => {
    expect(sourceState(status({ lastRun: { ...run, outcome: 'Failed', deleted: today } }), today)).toBe('ok');
  });

  it('has no state without an account, and prices none before a run', () => {
    expect(sourceState(status({ accounts: [] }), today)).toBe('empty');
    expect(sourceState(status({ page: 'Prices', accounts: [], lastRun: null, dataAsOf: null }), today)).toBe('empty');
    expect(sourceState(status({ page: 'EmployeeShares', lastRun: null }), today)).toBe('manual');
  });
});
