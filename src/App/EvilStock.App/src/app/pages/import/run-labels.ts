import type { ImportRunItem } from '../../api/generated/model';
import { DataSource, ImportOutcome } from '../../api/generated/model';
import type { BadgeTone } from '../../ui/badge/badge';
import type { IconName } from '../../ui/icon/icons';
import { plural } from '../../ui/format';

export interface OutcomeLabel {
  tone: BadgeTone;
  text: string;
  icon?: IconName;
}

/**
 * The badge of a run: an upload the server refused is Odmítnuto, a download that failed Selhalo, an upload the user
 * took back Smazáno.
 */
export function outcomeLabel(run: ImportRunItem): OutcomeLabel {
  if (run.deleted) return { tone: 'info', text: 'Smazáno', icon: 'trash-x' };
  switch (run.outcome) {
    case ImportOutcome.Succeeded:
      return { tone: 'success', text: 'V pořádku' };
    case ImportOutcome.SucceededWithWarnings:
      return { tone: 'warning', text: 'S varováním' };
    case ImportOutcome.Failed:
      return runKind(run) === 'upload'
        ? { tone: 'error', text: 'Odmítnuto', icon: 'ban' }
        : { tone: 'error', text: 'Selhalo' };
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
 * The error of a run, or its warnings; a download keeps only the type of its error, so it gets a sentence. The warnings
 * of a deleted upload are gone with its transactions.
 */
export function runNote(run: ImportRunItem): string {
  if (run.deleted) return '';
  if (run.error) return runKind(run) === 'download' ? 'Zdroj neodpověděl nebo odpověděl nečekaně.' : run.error;
  const [first = '', ...rest] = run.warnings;
  return rest.length === 0
    ? first
    : `${first} (a ${String(rest.length)} ${plural(rest.length, 'další', 'další', 'dalších')})`;
}

export function isUpload(run: ImportRunItem): boolean {
  return runKind(run) === 'upload';
}

/**
 * What wrote the run: an upload keeps the reason the server refused the file, a download only the type of its error, a
 * wallet download a sentence.
 */
function runKind(run: ImportRunItem): 'upload' | 'download' | 'walletDownload' {
  switch (run.source) {
    case DataSource.Portu:
    case DataSource.Revolut:
    case DataSource.Trezor:
    case DataSource.AnyCoin:
      return 'upload';
    case DataSource.Cnb:
    case DataSource.Yahoo:
    case DataSource.Trading212:
      return 'download';
    case DataSource.Blockchain:
      return 'walletDownload';
  }
}
