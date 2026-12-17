import type { SourceStatusItem } from '../../api/generated/model';
import { ImportOutcome, ImportPage } from '../../api/generated/model';
import type { BadgeTone } from '../../ui/badge/badge';
import type { IconName } from '../../ui/icon/icons';
import { daysBetween } from '../../investments/period';

/** A source's data older than this many days before today are stale. */
export const staleDays = 7;

export type SourceState = 'ok' | 'warning' | 'stale' | 'failed' | 'manual' | 'empty';

/**
 * The state of a source: a failed run first, then stale data, then a warning; employee shares are entered by hand and
 * a source without an account, a run or an account's data has no state.
 */
export function sourceState(status: SourceStatusItem, today: string): SourceState {
  const run = status.lastRun;
  if (status.page !== ImportPage.Prices && status.accounts.length === 0) return 'empty';
  if (status.page === ImportPage.EmployeeShares) return 'manual';
  if (!run) return 'empty';
  if (status.failed) return 'failed';
  if (status.page !== ImportPage.Prices && !status.dataAsOf) return 'empty';
  if (status.dataAsOf && daysBetween(status.dataAsOf, today) > staleDays) return 'stale';
  if (run.outcome === ImportOutcome.SucceededWithWarnings) return 'warning';
  return 'ok';
}

export interface StateLabel {
  text: string;
  tone?: BadgeTone;
  icon?: IconName;
}

export const stateLabels: Record<SourceState, StateLabel> = {
  ok: { text: 'V pořádku', tone: 'success' },
  warning: { text: 'S varováním', tone: 'warning' },
  stale: { text: 'Stará data', tone: 'warning', icon: 'calendar-exclamation' },
  failed: { text: 'Selhalo', tone: 'error' },
  manual: { text: 'Ručně', icon: 'pencil' },
  empty: { text: 'Bez dat' },
};
