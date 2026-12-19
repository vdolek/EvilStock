import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { PriceDownloadsService, Trading212DownloadsService, WalletDownloadsService } from '../../api/generated';
import type { SourceStatusItem } from '../../api/generated/model';
import { ImportOutcome, ImportPage } from '../../api/generated/model';
import { ImportPageLink, importPages } from '../../shell/navigation';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { formatCount, formatDateTime, formatDay, formatTime, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import type { IconName } from '../../ui/icon/icons';
import { PageHeader } from '../../ui/page-header/page-header';
import { Spinner } from '../../ui/spinner/spinner';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { pragueDay } from '../../ui/calendar/day';
import { stateLabels } from '../../investments/source-state';
import { SourceStatuses } from '../../investments/source-statuses';

/** A source's main action: a download here, or a link to its page. */
interface SourceAction {
  text: string;
  icon: IconName;
  download?: ImportPage;
}

interface SourceRow {
  link: ImportPageLink;
  status: SourceStatusItem;
  action: SourceAction;
}

const uploadActions: Partial<Record<ImportPage, SourceAction>> = {
  [ImportPage.Portu]: { text: 'Nahrát export', icon: 'upload' },
  [ImportPage.Revolut]: { text: 'Nahrát výpis', icon: 'upload' },
  [ImportPage.Trezor]: { text: 'Nahrát soubor', icon: 'upload' },
  [ImportPage.EmployeeShares]: { text: 'Nový zápis', icon: 'plus' },
};

/** The state of every source: what is fine, what needs a hand, and each source's main action. */
@Component({
  selector: 'app-import',
  imports: [Alert, Badge, Button, Card, DataList, Icon, PageHeader, RouterLink, Spinner, StatTile, Tooltip],
  templateUrl: './import.html',
  styleUrl: './import.css',
})
export class Import {
  protected readonly sources = inject(SourceStatuses);
  private readonly trading212 = inject(Trading212DownloadsService);
  private readonly wallets = inject(WalletDownloadsService);
  private readonly prices = inject(PriceDownloadsService);

  protected readonly rows = computed<SourceRow[]>(() => {
    const statuses = new Map(this.sources.statuses().map((status) => [status.page, status]));
    return importPages.flatMap((link) => {
      const status = statuses.get(link.page);
      if (!status) return [];
      const download = status.canDownload
        ? { text: 'Stáhnout teď', icon: 'cloud-download' as const, download: link.page }
        : undefined;
      const action = download ?? uploadActions[link.page] ?? { text: 'Otevřít', icon: 'chevron-right' as const };
      return [{ link, status, action }];
    });
  });
  /** The sources with data or runs, those of them in order, and the first source in the worst state, as the import mark. */
  protected readonly health = computed(() => {
    const states = this.sources.states();
    const worst = this.sources.worst();
    const tracked = this.rows().filter((row) => states.get(row.link.page) !== 'empty');
    const problems = tracked.filter((row) => !['ok', 'manual'].includes(states.get(row.link.page) ?? ''));
    const first = worst ? tracked.find((row) => states.get(row.link.page) === worst) : undefined;
    return {
      value: `${formatCount(tracked.length - problems.length)} z ${formatCount(tracked.length)}`,
      detail: first && worst ? `${first.link.label}: ${stateLabels[worst].text.toLowerCase()}` : 'Vše je v pořádku',
    };
  });
  protected readonly lastDownload = computed(() => {
    const latest = this.rows()
      .filter((row) => row.status.lastDownload)
      .sort((a, b) => (b.status.lastDownload ?? '').localeCompare(a.status.lastDownload ?? ''))
      .at(0);
    return latest?.status.lastDownload
      ? { time: moment(latest.status.lastDownload), source: latest.link.label }
      : undefined;
  });
  protected readonly nextDownload = computed(() => {
    const next = this.rows()
      .filter((row) => row.status.nextDownload)
      .sort((a, b) => (a.status.nextDownload ?? '').localeCompare(b.status.nextDownload ?? ''))
      .at(0);
    return next?.status.nextDownload ? { time: moment(next.status.nextDownload), source: next.link.label } : undefined;
  });

  protected readonly unpairedTransfers = computed(() => {
    const count = this.sources.unpairedTransfers();
    return count === undefined ? '–' : formatCount(count);
  });

  protected readonly unpairedDetail = computed(() => {
    const count = this.sources.unpairedTransfers();
    if (count === undefined) return undefined;
    return count > 0 ? 'Čekají na rozhodnutí' : 'Vše je spárované';
  });

  protected readonly downloading = signal<ImportPage | 'all' | undefined>(undefined);
  protected readonly downloadFailed = signal(false);

  protected readonly stateLabels = stateLabels;
  protected readonly formatDay = formatDay;

  protected stateOf(row: SourceRow) {
    return stateLabels[this.sources.states().get(row.link.page) ?? 'empty'];
  }

  protected lastRunText(row: SourceRow): string {
    const run = row.status.lastRun;
    if (!run) return row.link.page === ImportPage.EmployeeShares ? 'Ruční zápis' : 'Zatím žádný běh';
    return formatDateTime(run.started);
  }

  protected lastRunDetail(row: SourceRow): string {
    const run = row.status.lastRun;
    if (!run) return '';
    const rows =
      run.outcome === ImportOutcome.Failed
        ? 'selhalo'
        : run.newRows === 0
          ? 'beze změn'
          : `${formatCount(run.newRows)} ${plural(run.newRows, 'nový řádek', 'nové řádky', 'nových řádků')}`;
    const next = row.status.nextDownload;
    return next ? `${rows} · další v ${formatTime(next)}` : rows;
  }

  protected accountsText(row: SourceRow): string {
    if (row.link.page === ImportPage.Prices) return 'ČNB, ČSÚ, Yahoo Finance';
    return row.status.accounts.length > 0 ? row.status.accounts.join(', ') : '–';
  }

  protected async download(page: ImportPage): Promise<void> {
    this.downloading.set(page);
    this.downloadFailed.set(false);
    try {
      await this.start(page);
    } catch {
      this.downloadFailed.set(true);
    } finally {
      this.downloading.set(undefined);
      this.sources.resource.reload();
    }
  }

  protected async downloadAll(): Promise<void> {
    this.downloading.set('all');
    this.downloadFailed.set(false);
    const pages = this.rows()
      .filter((row) => row.action.download)
      .map((row) => row.link.page);
    const outcomes = await Promise.allSettled(pages.map((page) => this.start(page)));
    if (outcomes.some((outcome) => outcome.status === 'rejected')) this.downloadFailed.set(true);
    this.downloading.set(undefined);
    this.sources.resource.reload();
  }

  private start(page: ImportPage): Promise<unknown> {
    switch (page) {
      case ImportPage.Trading212:
        return firstValueFrom(this.trading212.createTrading212Download());
      case ImportPage.Trezor:
        return firstValueFrom(this.wallets.createWalletDownload());
      default:
        return firstValueFrom(this.prices.createPriceDownload());
    }
  }
}

/** The time of a moment today, its date and time on another day. */
function moment(value: string): string {
  return pragueDay(new Date(value)) === pragueDay(new Date()) ? formatTime(value) : formatDateTime(value);
}
