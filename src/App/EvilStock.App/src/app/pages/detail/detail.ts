import { Component, computed, inject, input, linkedSignal, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { getInvestmentHistoryResource } from '../../api/generated';
import type { GetInvestmentHistoryParams, InvestmentHistoryItem } from '../../api/generated/model';
import { AssetsCard } from '../../investments/assets-card/assets-card';
import { CopyLink } from '../../investments/copy-link';
import { HistorySummary } from '../../investments/history-summary/history-summary';
import { Holding, HoldingsTable } from '../../investments/holdings-table/holdings-table';
import { periodNames } from '../../investments/period';
import { PeriodPicker } from '../../investments/period-picker';
import { BackTrail } from '../../investments/back-trail';
import { priceDownload } from '../../investments/price-download';
import { PriceDownloadAlerts } from '../../investments/price-download-alerts';
import { Selection, untaggedId, untaggedName } from '../../investments/selection';
import { platformNames } from '../../investments/names';
import { TransactionCard } from '../../investments/transaction-card/transaction-card';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Sort } from '../../ui/data-list/sort';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, formatDay, plural } from '../../ui/format';
import type { IconName } from '../../ui/icon/icons';
import { Crumb, PageHeader } from '../../ui/page-header/page-header';
import { Spinner } from '../../ui/spinner/spinner';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { sameJson } from '../../investments/query-params';

/** What a detail shows: one portfolio, or the portfolios of a tag. */
interface Subject {
  heading: string;
  icon: IconName;
  subtitle: string;
  crumbs: Crumb[];
  /** The query of the detail's portfolios, without the days. */
  scope: Pick<GetInvestmentHistoryParams, 'portfolioIds' | 'tagIds' | 'untagged'>;
  /** The selection of the Transakce page with the same portfolios. */
  transactions: { mode: 'tags' | 'portfolios'; checked: ReadonlySet<string> };
}

/** A portfolio or a tag in the period the user came with: its summary, assets and transactions. */
@Component({
  selector: 'app-detail',
  imports: [
    Alert,
    AssetsCard,
    BusyOverlay,
    Button,
    Card,
    CopyLink,
    EmptyState,
    HistorySummary,
    HoldingsTable,
    PageHeader,
    PeriodPicker,
    PriceDownloadAlerts,
    RouterLink,
    Spinner,
    Tooltip,
    TransactionCard,
  ],
  templateUrl: './detail.html',
  styleUrl: '../../investments/board.css',
  providers: [Selection],
  host: { '(document:visibilitychange)': 'selection.refreshToday()' },
})
export class Detail {
  /** The portfolio of a portfolio's detail, from the address. */
  readonly portfolioId = input<string>();
  /** The tag of a tag's detail, from the address; `untagged` for the portfolios without one. */
  readonly tagId = input<string>();

  protected readonly selection = inject(Selection);
  protected readonly trail = inject(BackTrail);

  /** The detail's portfolio or tag; none while they load or when there is no such one. */
  protected readonly subject = computed<Subject | undefined>(() => {
    const overview = this.selection.linkParams();
    const portfolioId = this.portfolioId();
    if (portfolioId !== undefined) {
      const accounts = this.selection.accounts.hasValue() ? this.selection.accounts.value() : [];
      const account = accounts.find((candidate) => candidate.portfolios.some((item) => item.id === portfolioId));
      const portfolio = account?.portfolios.find((item) => item.id === portfolioId);
      if (!account || !portfolio) return undefined;
      const platform = platformNames[account.platform];
      const ofPlatform = accounts.filter((item) => item.platform === account.platform);
      const names = this.selection.names();
      const shown = names.portfolio(account.platform, account.name, portfolio.name);
      const accountShown =
        !names.hidesAccount(account.platform) && !names.joinsPortfolio(account.platform, account.name);
      return {
        heading: shown.name,
        icon: 'folder',
        subtitle: shown.where,
        crumbs: [
          { label: 'Přehled', link: '/', queryParams: overview },
          {
            label: platform,
            link: '/',
            queryParams: this.portfoliosParams(ofPlatform.flatMap((item) => item.portfolios)),
          },
          ...(accountShown
            ? [{ label: account.name, link: '/', queryParams: this.portfoliosParams(account.portfolios) }]
            : []),
        ],
        scope: { portfolioIds: [portfolioId] },
        transactions: { mode: 'portfolios', checked: new Set([portfolioId]) },
      };
    }
    const tagId = this.tagId() ?? '';
    const tags = this.selection.tags.hasValue() ? this.selection.tags.value() : [];
    const tag = tagId === untaggedId ? { id: untaggedId, name: untaggedName } : tags.find((item) => item.id === tagId);
    if (!tag) return undefined;
    return {
      heading: tag.name,
      icon: tagId === untaggedId ? 'tag-off' : 'tag',
      subtitle: tagId === untaggedId ? 'Portfolia bez štítku' : 'Štítek',
      crumbs: [
        { label: 'Přehled', link: '/', queryParams: overview },
        { label: 'Štítky', link: '/', queryParams: this.selection.pageParams('tags', new Set()) },
      ],
      scope: tagId === untaggedId ? { tagIds: [], untagged: true } : { tagIds: [tagId], untagged: false },
      transactions: { mode: 'tags', checked: new Set([tagId]) },
    };
  });
  /** Whether the accounts and tags are known and name no such portfolio or tag. */
  protected readonly notFound = computed(() => {
    const known =
      this.portfolioId() !== undefined ? this.selection.accounts.hasValue() : this.selection.tags.hasValue();
    return known && !this.subject();
  });
  protected readonly loadError = computed(() => {
    return this.selection.accounts.error() !== undefined || this.selection.tags.error() !== undefined;
  });

  protected readonly params = computed<GetInvestmentHistoryParams | undefined>(
    () => {
      const range = this.selection.range();
      const scope = this.subject()?.scope;
      return range && scope && { ...range, ...scope };
    },
    { equal: sameJson },
  );
  protected readonly history = getInvestmentHistoryResource(this.params);
  private readonly assetsCard = viewChild(AssetsCard);
  protected readonly prices = priceDownload(() => {
    this.history.reload();
    this.assetsCard()?.reload();
  });
  /** The last history of this detail, kept while the next one loads. */
  protected readonly data = linkedSignal<InvestmentHistoryItem | undefined, InvestmentHistoryItem | undefined>({
    source: () => (this.history.hasValue() ? this.history.value() : undefined),
    computation: (value, previous) => value ?? previous?.value,
  });
  /** The detail's first transaction; one with none up to its last day starts on that day instead. */
  protected readonly firstTransaction = computed(() => {
    const total = this.data()?.total;
    return total && total.from < total.to ? total.from : undefined;
  });
  protected readonly dataAsOf = computed(() => {
    const days = (this.data()?.portfolios ?? []).flatMap((portfolio) =>
      portfolio.dataAsOf ? [portfolio.dataAsOf] : [],
    );
    return days.length > 0 ? days.reduce((oldest, day) => (day < oldest ? day : oldest)) : undefined;
  });
  protected readonly subtitle = computed(() => {
    const subject = this.subject();
    const data = this.data();
    if (!subject) return undefined;
    const parts = [subject.subtitle];
    if (this.tagId() !== undefined && data) {
      const count = data.portfolios.length;
      parts.push(`${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}`);
    }
    const asOf = this.dataAsOf();
    if (asOf) parts.push(`data k ${formatDay(asOf)}`);
    return parts.join(' · ');
  });

  protected readonly portfolios = computed(() =>
    (this.data()?.portfolios ?? []).map((portfolio): Holding => {
      const shown = this.selection.names().portfolio(portfolio.platform, portfolio.account, portfolio.name);
      return { ...portfolio, id: portfolio.portfolioId, name: shown.name, where: shown.where };
    }),
  );
  protected readonly sort = signal<Sort>({ column: 'value', direction: 'descending' });
  protected readonly total = computed(() => this.data()?.days.at(-1)?.value ?? 0);
  protected readonly periodName = computed(() => periodNames[this.selection.period()]);

  protected readonly transactionQuery = computed(() => this.params());
  protected readonly transactionParams = computed(() => {
    const transactions = this.subject()?.transactions;
    return transactions ? this.selection.pageParams(transactions.mode, transactions.checked) : {};
  });

  private portfoliosParams(portfolios: readonly { id: string }[]) {
    return this.selection.pageParams('portfolios', new Set(portfolios.map((portfolio) => portfolio.id)));
  }
}
