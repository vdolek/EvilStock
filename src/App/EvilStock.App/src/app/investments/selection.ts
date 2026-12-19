import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Params, Router } from '@angular/router';
import { map } from 'rxjs';
import { listAccountsResource, listTagsResource } from '../api/generated';
import type { GetInvestmentHistoryParams } from '../api/generated/model';
import { Platform } from '../api/generated/model';
import { CheckTreeNode, leafIds } from '../ui/check-tree/check-tree';
import { formatCount, plural } from '../ui/format';
import { AssetGroup, ChartView, Filter, Mode, TableView, filterParams, readFilter } from './filter';
import { DayRange, pragueDay } from '../ui/calendar/day';
import { Period, firstDay, isDay, periodRange } from './period';
import { InvestmentLinks } from './investment-links';
import { PortfolioNames, platformNames } from './names';
import { selectionTree } from './selection-tree';

/** The selected portfolios as a query names them. */
export type SelectionParams = Pick<GetInvestmentHistoryParams, 'portfolioIds' | 'tagIds' | 'untagged' | 'allTags'>;

interface Zoom {
  readonly back: Pick<Filter, 'period' | 'from' | 'to'>;
  readonly from: string;
  readonly to: string;
}

/** The check of the portfolios without a tag in the tag list. */
export const untaggedId = 'untagged';
export const untaggedName = 'Bez štítku';

/** The selection, period and day of an investment page; they live in the page's address. */
@Injectable()
export class Selection {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly filter = toSignal(this.route.queryParamMap.pipe(map(readFilter)), { requireSync: true });

  private pending?: Filter;
  /** The period and days before the last zoom into the chart, with the zoomed range. */
  private readonly zoomed = signal<Zoom | undefined>(undefined);

  /** Today in Prague, kept current. */
  readonly today = signal(pragueDay(new Date()));

  readonly accounts = listAccountsResource();
  private readonly accountList = computed(() => (this.accounts.hasValue() ? this.accounts.value() : []));
  readonly tree = computed(() => selectionTree(this.accountList()));
  readonly names = computed(() => new PortfolioNames(this.accountList()));
  readonly allIds = computed(() => leafIds(this.tree()));
  /** The platform of each portfolio. */
  readonly platforms = computed(
    () =>
      new Map(
        this.accountList().flatMap((account) =>
          account.portfolios.map((portfolio) => [portfolio.id, account.platform] as const),
        ),
      ),
  );
  readonly checkedPortfolios = computed(() => checkedOf(this.allIds(), this.filter().portfolios));

  readonly tags = listTagsResource();
  private readonly tagList = computed(() => (this.tags.hasValue() ? this.tags.value() : []));
  private readonly untaggedIds = computed(() => {
    const tagged = new Set(this.tagList().flatMap((tag) => tag.portfolioIds));
    return this.allIds().filter((id) => !tagged.has(id));
  });
  /** The tags with the number of their portfolios, and the portfolios without a tag when there is one. */
  readonly tagNodes = computed<CheckTreeNode[]>(() => {
    const known = new Set(this.allIds());
    const untagged = this.untaggedIds().length;
    return [
      ...this.tagList().map((tag) => ({
        id: tag.id,
        label: tag.name,
        icon: 'tag' as const,
        detail: formatCount(tag.portfolioIds.filter((id) => known.has(id)).length),
      })),
      ...(untagged > 0
        ? [{ id: untaggedId, label: untaggedName, icon: 'tag-off' as const, detail: formatCount(untagged) }]
        : []),
    ];
  });
  readonly allTagIds = computed(() => leafIds(this.tagNodes()));
  readonly checkedTags = computed(() => checkedOf(this.allTagIds(), this.filter().tags));
  readonly hasTags = computed(() => this.tagList().length > 0);

  /** A page starts by tags when there is one. */
  readonly mode = computed<Mode>(() => (this.hasTags() ? (this.filter().mode ?? 'tags') : 'portfolios'));
  /** The checked tags or portfolios, by the mode. */
  readonly checked = computed(() => (this.mode() === 'tags' ? this.checkedTags() : this.checkedPortfolios()));

  readonly period = computed(() => this.filter().period);
  /** The last day of the period: today, or the day a custom period names. */
  readonly to = computed(() => (this.period() === 'custom' ? (this.filter().to ?? this.today()) : this.today()));
  readonly customFrom = computed(() => this.filter().from ?? `${this.today().slice(0, 4)}-01-01`);

  /** Why the custom range cannot be shown; every other period is valid. */
  readonly rangeError = computed(() => {
    if (this.period() !== 'custom') return undefined;
    const from = this.customFrom();
    const to = this.to();
    if (!isDay(from) || from < firstDay) return 'Zadejte den Od od 1. 1. 2000.';
    if (!isDay(to) || to < firstDay || to > this.today()) return 'Zadejte den Do nejpozději dnes.';
    return from > to ? 'Den Od musí být nejpozději v den Do.' : undefined;
  });

  /** The days of the period, while they are valid. */
  readonly range = computed(
    () => (this.rangeError() ? undefined : periodRange(this.period(), this.to(), this.customFrom())),
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );

  /**
   * The portfolios of a query, once there is a portfolio and the selection is known; the untagged portfolios need the
   * accounts too. Every portfolio checked asks for all of them without listing them; no tag checked asks for every tag
   * at once, before the tags are known, so that a table has a row for each.
   */
  readonly portfolioParams = computed<SelectionParams | undefined>(
    () => {
      const { mode, tags, portfolios } = this.filter();
      if (!tags?.size && (mode === 'tags' || (mode === undefined && !portfolios?.size))) return { allTags: true };
      const accountsKnown = this.accounts.hasValue() || this.accounts.error() !== undefined;
      const tagsKnown = this.tags.hasValue() || this.tags.error() !== undefined;
      if (!accountsKnown || !tagsKnown || this.allIds().length === 0) return undefined;
      const checked = this.checked();
      if (this.mode() === 'portfolios') {
        const narrowed = checked.size > 0 && checked.size < this.allIds().length;
        return narrowed ? { portfolioIds: [...checked] } : {};
      }
      const chosen = checked.size > 0 ? checked : new Set(this.allTagIds());
      return { tagIds: [...chosen].filter((id) => id !== untaggedId), untagged: chosen.has(untaggedId) };
    },
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );

  /** The history query: the portfolios and the period, while the period is valid. */
  readonly params = computed<GetInvestmentHistoryParams | undefined>(
    () => {
      const range = this.range();
      const portfolios = this.portfolioParams();
      return range && portfolios && { ...range, ...portfolios };
    },
    // A change of the address that leaves the query as it was, such as the chart's view, loads nothing.
    { equal: (a, b) => JSON.stringify(a) === JSON.stringify(b) },
  );

  /** The query of a link to another investment page: the selection and the period, without the chart. */
  readonly linkParams = computed<Params>(() => {
    const { mode, tags, portfolios, period, from, to } = this.filter();
    return withoutDefaults(filterParams({ mode, tags, portfolios, period, from, to }));
  });

  /** The query of a link to another investment page with another selection and the same period. */
  pageParams(mode: Mode, checked: ReadonlySet<string>): Params {
    const { period, from, to } = this.filter();
    const listed = checked.size > 0 ? checked : undefined;
    return withoutDefaults(
      filterParams({ mode, ...(mode === 'tags' ? { tags: listed } : { portfolios: listed }), period, from, to }),
    );
  }

  constructor() {
    const links = inject(InvestmentLinks);
    effect(() => {
      links.params.set(this.linkParams());
    });
  }

  /** What the chart shows. */
  readonly chart = computed<ChartView>(() => this.filter().chart ?? 'value');
  readonly addOutflows = computed(() => this.filter().addOutflows ?? false);
  /** The overview's table; the portfolios of the tag mode are the default table in the portfolio mode. */
  readonly table = computed<TableView>(() => {
    const table = this.filter().table ?? 'groups';
    return table === 'portfolios' && this.mode() !== 'tags' ? 'groups' : table;
  });

  /** The selection's summary on the page and in its button. */
  readonly summary = computed(() => this.summaryOf(this.mode(), this.checked()));
  readonly description = computed(() => this.describe(this.mode(), this.checked()));
  readonly portfolioCount = computed(() => portfolioCount(this.selectedPortfolios(this.mode(), this.checked()).size));

  /** The portfolios that `checked` selects in `mode`; nothing checked selects every portfolio. */
  selectedPortfolios(mode: Mode, checked: ReadonlySet<string>): ReadonlySet<string> {
    if (checked.size === 0) return new Set(this.allIds());
    if (mode === 'portfolios') return checked;
    const known = new Set(this.allIds());
    const tagged = this.tagList()
      .filter((tag) => checked.has(tag.id))
      .flatMap((tag) => tag.portfolioIds.filter((id) => known.has(id)));
    return new Set([...tagged, ...(checked.has(untaggedId) ? this.untaggedIds() : [])]);
  }

  /** "Vše", or how many tags or portfolios of all are checked. */
  summaryOf(mode: Mode, checked: ReadonlySet<string>): string {
    if (checked.size === 0) return 'Vše';
    const total = (mode === 'tags' ? this.allTagIds() : this.allIds()).length;
    const of =
      mode === 'tags'
        ? plural(total, 'štítku', 'štítků', 'štítků')
        : plural(total, 'portfolia', 'portfolií', 'portfolií');
    return `${formatCount(checked.size)} z ${formatCount(total)} ${of}`;
  }

  /** The summary with the number of the portfolios selected, or the platforms of the portfolios checked. */
  describe(mode: Mode, checked: ReadonlySet<string>): string {
    const end =
      mode === 'portfolios' && checked.size > 0
        ? this.platformNames(checked)
        : portfolioCount(this.selectedPortfolios(mode, checked).size);
    return `${this.summaryOf(mode, checked)} · ${end}`;
  }

  /** The names of the platforms that hold one of `portfolios`. */
  platformNames(portfolios: ReadonlySet<string>): string {
    const platforms = new Set([...portfolios].map((id) => this.platforms().get(id)));
    return Object.values(Platform)
      .filter((platform) => platforms.has(platform))
      .map((platform) => platformNames[platform])
      .join(', ');
  }

  /** The periods that end today follow it past midnight. */
  refreshToday(): void {
    this.today.set(pragueDay(new Date()));
  }

  /** The zoom into the chart while its range stays chosen. */
  readonly zoom = computed(() => {
    const zoom = this.zoomed();
    const filter = this.filter();
    return zoom && filter.period === 'custom' && filter.from === zoom.from && filter.to === zoom.to ? zoom : undefined;
  });

  /** Chooses a range of the chart as a custom period; a zoom within a zoom goes back to before the first. */
  zoomTo(from: string, to: string): void {
    const filter = this.pending ?? this.filter();
    const zoomed = this.zoomed();
    const within = zoomed && filter.period === 'custom' && filter.from === zoomed.from && filter.to === zoomed.to;
    const back = within ? zoomed.back : { period: filter.period, from: filter.from, to: filter.to };
    this.zoomed.set({ back, from, to });
    // The zoom keeps its last day in the address, even today, so that it does not grow at midnight.
    this.update({ period: 'custom', from, to });
  }

  /** Returns to the period and days before the zoom. */
  zoomOut(): void {
    const zoom = this.zoom();
    if (!zoom) return;
    this.zoomed.set(undefined);
    this.update(zoom.back);
  }

  chooseChart(chart: ChartView): void {
    this.update({ chart });
  }

  chooseAddOutflows(added: boolean): void {
    this.update({ addOutflows: added || undefined });
  }

  /** The kinds the assets table shows; none checked shows every kind. */
  readonly kinds = computed<ReadonlySet<AssetGroup>>(() => this.filter().kinds ?? new Set(), {
    equal: (a, b) => a.size === b.size && [...a].every((kind) => b.has(kind)),
  });

  chooseKinds(kinds: ReadonlySet<AssetGroup>): void {
    this.update({ kinds: kinds.size > 0 ? kinds : undefined });
  }

  /** The currencies the assets table shows; none checked shows every currency. */
  readonly currencies = computed<ReadonlySet<string>>(() => this.filter().currencies ?? new Set(), {
    equal: (a, b) => a.size === b.size && [...a].every((currency) => b.has(currency)),
  });

  chooseCurrencies(currencies: ReadonlySet<string>): void {
    this.update({ currencies: currencies.size > 0 ? currencies : undefined });
  }

  chooseTable(table: TableView): void {
    this.update({ table: table === 'groups' ? undefined : table });
  }

  /** A custom period starts at `start`, where the period before it started. */
  choosePeriod(period: Period, start: string | undefined): void {
    const filter = this.pending ?? this.filter();
    const from = filter.from;
    this.update({ period, from: period === 'custom' && filter.period !== 'custom' ? (start ?? from) : from });
  }

  /** A custom range that ends today leaves its end out of the address, so that it follows today. */
  chooseRange(range: DayRange): void {
    this.update({ from: range.from, to: range.to === this.today() ? undefined : range.to });
  }

  /** Writes the mode and its checks; nothing checked or the default mode leaves them out of the address. */
  choose(mode: Mode, checked: ReadonlySet<string>): void {
    const listed = checked.size > 0 ? checked : undefined;
    this.update({
      mode: mode === 'portfolios' && (this.hasTags() || listed) ? mode : undefined,
      // A switch of the mode leaves the portfolios of the tag mode for the default table.
      ...(mode !== this.mode() && (this.pending ?? this.filter()).table === 'portfolios' ? { table: undefined } : {}),
      ...(mode === 'tags' ? { tags: listed } : { portfolios: listed }),
    });
  }

  /** A change made before the address took the previous one builds on it. */
  private update(changes: Partial<Filter>): void {
    const next = { ...(this.pending ?? this.filter()), ...changes };
    this.pending = next;
    void this.router
      .navigate([], {
        relativeTo: this.route,
        queryParams: filterParams(next),
        queryParamsHandling: 'merge',
        replaceUrl: true,
      })
      .finally(() => {
        if (this.pending === next) this.pending = undefined;
      });
  }
}

/** The parameters that are set. */
function withoutDefaults(params: Params): Params {
  return Object.fromEntries(Object.entries(params).filter(([, value]) => value !== null));
}

/** The listed ones of `ids` that still exist. */
function checkedOf(ids: readonly string[], listed: ReadonlySet<string> | undefined): ReadonlySet<string> {
  return new Set(listed ? ids.filter((id) => listed.has(id)) : []);
}

export function portfolioCount(count: number): string {
  return `${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}`;
}
