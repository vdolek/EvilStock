import type { ImportRunItem } from '../../api/generated/model';
import { DataSource, ImportOutcome } from '../../api/generated/model';
import type { BadgeTone } from '../../ui/badge/badge';
import type { IconName } from '../../ui/icon/icons';
import type { PortfolioNames } from '../../investments/names';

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

/** The source of a run with its account; a platform's only account goes unnamed. */
export function sourceLabel(run: ImportRunItem, names?: PortfolioNames): string {
  const account = run.accountId && names?.hidesAccountOf(run.accountId) ? undefined : run.accountName;
  switch (run.source) {
    case DataSource.Cnb:
      return 'ČNB';
    case DataSource.Csu:
      return 'ČSÚ';
    case DataSource.Yahoo:
      return 'Yahoo Finance';
    case DataSource.Portu:
      return account ? `Portu · ${account}` : 'Portu';
    case DataSource.Trading212:
      return account ? `Trading 212 · ${account}` : 'Trading 212';
    case DataSource.Revolut:
      return account ? `Revolut · ${account}` : 'Revolut';
    case DataSource.Trezor:
      return account ? `Trezor · ${account}` : 'Trezor';
    case DataSource.Blockchain:
      return account ? `Blockchain · ${account}` : 'Blockchain';
    case DataSource.AnyCoin:
      return account ? `AnyCoin · ${account}` : 'AnyCoin';
  }
}

/**
 * The error of a run, or its first warning; a download keeps only the type of its error, so it gets a sentence. The
 * warnings of a deleted upload are gone with its transactions.
 */
export function runNote(run: ImportRunItem): string {
  if (run.deleted) return '';
  if (run.error) return runKind(run) === 'download' ? 'Zdroj neodpověděl nebo odpověděl nečekaně.' : run.error;
  return run.warnings[0] ?? '';
}

/** The warnings of a run beyond its note. */
export function moreWarnings(run: ImportRunItem): number {
  return run.deleted || run.error ? 0 : Math.max(run.warnings.length - 1, 0);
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
    case DataSource.Csu:
    case DataSource.Yahoo:
    case DataSource.Trading212:
      return 'download';
    case DataSource.Blockchain:
      return 'walletDownload';
  }
}
