import type { ImportRunItem } from '../../api/generated/model';
import { DataSource, ImportOutcome } from '../../api/generated/model';
import type { BadgeTone } from '../../ui/badge/badge';
import { plural } from '../../ui/format';

export interface OutcomeLabel {
  tone: BadgeTone;
  text: string;
}

/**
 * The badge of a run: an upload the server refused is Odmítnuto, a download that failed Selhalo, an upload the user
 * took back Smazáno.
 */
export function outcomeLabel(run: ImportRunItem): OutcomeLabel {
  if (run.deleted) return { tone: 'info', text: 'Smazáno' };
  switch (run.outcome) {
    case ImportOutcome.Succeeded:
      return { tone: 'success', text: 'V pořádku' };
    case ImportOutcome.SucceededWithWarnings:
      return { tone: 'warning', text: 'S varováním' };
    case ImportOutcome.Failed:
      return { tone: 'error', text: uploaded(run) ? 'Odmítnuto' : 'Selhalo' };
  }
}

export function sourceLabel(run: ImportRunItem): string {
  switch (run.source) {
    case DataSource.Cnb:
      return 'ČNB';
    case DataSource.Yahoo:
      return 'Yahoo Finance';
    case DataSource.Portu:
      return run.accountName ? `Portu · ${run.accountName}` : 'Portu';
    case DataSource.Trading212:
      return run.accountName ? `Trading 212 · ${run.accountName}` : 'Trading 212';
    case DataSource.Revolut:
      return run.accountName ? `Revolut · ${run.accountName}` : 'Revolut';
    case DataSource.Trezor:
      return run.accountName ? `Trezor · ${run.accountName}` : 'Trezor';
    case DataSource.Blockchain:
      return run.accountName ? `Blockchain · ${run.accountName}` : 'Blockchain';
    case DataSource.AnyCoin:
      return run.accountName ? `AnyCoin · ${run.accountName}` : 'AnyCoin';
  }
}

/**
 * The error of a run, or its warnings; a price or Trading 212 download keeps only the type of its error, so it gets a
 * sentence. The warnings of a deleted upload are gone with its transactions.
 */
export function runNote(run: ImportRunItem): string {
  if (run.deleted) return '';
  if (run.error) return keepsTypeOnly(run) ? 'Zdroj neodpověděl nebo odpověděl nečekaně.' : run.error;
  const [first = '', ...rest] = run.warnings;
  return rest.length === 0
    ? first
    : `${first} (a ${String(rest.length)} ${plural(rest.length, 'další', 'další', 'dalších')})`;
}

/** Whether the run is an upload of a file, whose error is the reason the server refused it. */
function uploaded(run: ImportRunItem): boolean {
  return !keepsTypeOnly(run) && run.source !== DataSource.Blockchain;
}

/** Whether the run is a download whose error holds only the type of the exception. */
function keepsTypeOnly(run: ImportRunItem): boolean {
  return run.source === DataSource.Cnb || run.source === DataSource.Yahoo || run.source === DataSource.Trading212;
}
