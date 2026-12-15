import { Injectable, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import { listAccountsResource, listTagsResource } from '../../api/generated';
import type { GetInvestmentHistoryParams } from '../../api/generated/model';
import { CheckTreeNode, leafIds } from '../../ui/check-tree/check-tree';
import { formatCount, plural } from '../../ui/format';
import { Filter, Mode, filterParams, readFilter } from './filter';
import { Period, firstDay, isDay, periodRange, pragueDay } from './period';
import { selectionTree } from './selection-tree';

interface Zoom {
  readonly back: Pick<Filter, 'period' | 'from' | 'to'>;
  readonly from: string;
  readonly to: string;
}

/** The check of the portfolios without a tag in the tag list. */
export const untaggedId = 'untagged';
export const untaggedName = 'Bez štítku';

/** The overview's selection, period and day; they live in the page's address. */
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
  readonly tree = computed(() => selectionTree(this.accounts.hasValue() ? this.accounts.value() : []));
  readonly allIds = computed(() => leafIds(this.tree()));
  readonly checkedPortfolios = computed(() => checkedOf(this.allIds(), this.filter().portfolios));

  readonly tags = listTagsResource();
  private readonly tagList = computed(() => (this.tags.hasValue() ? this.tags.value() : []));
  private readonly untaggedIds = computed(() => {
    const tagged = new Set(this.tagList().flatMap((tag) => tag.portfolioIds));
    return this.allIds().filter((id) => !tagged.has(id));
  });
  readonly tagNodes = computed<CheckTreeNode[]>(() => [
    ...this.tagList().map((tag) => ({ id: tag.id, label: tag.name, icon: 'tag' as const })),
    ...(this.untaggedIds().length > 0 ? [{ id: untaggedId, label: untaggedName, icon: 'tag-off' as const }] : []),
  ]);
  readonly allTagIds = computed(() => leafIds(this.tagNodes()));
  readonly checkedTags = computed(() => checkedOf(this.allTagIds(), this.filter().tags));
  readonly hasTags = computed(() => this.tagList().length > 0);

  /** The overview starts by tags when there is one. */
  readonly mode = computed<Mode>(() => (this.hasTags() ? (this.filter().mode ?? 'tags') : 'portfolios'));
  /** The checked tags or portfolios, by the mode. */
  readonly checked = computed(() => (this.mode() === 'tags' ? this.checkedTags() : this.checkedPortfolios()));
  /** The portfolios the checked tags or portfolios select. */
  private readonly selectedPortfolios = computed<ReadonlySet<string>>(() => {
    if (this.mode() === 'portfolios') return this.checkedPortfolios();
    const checked = this.checkedTags();
    const known = new Set(this.allIds());
    const tagged = this.tagList()
      .filter((tag) => checked.has(tag.id))
      .flatMap((tag) => tag.portfolioIds.filter((id) => known.has(id)));
    return new Set([...tagged, ...(checked.has(untaggedId) ? this.untaggedIds() : [])]);
  });

  readonly period = computed(() => this.filter().period);
  readonly to = computed(() => this.filter().to ?? this.today());
  readonly customFrom = computed(() => this.filter().from ?? `${this.today().slice(0, 4)}-01-01`);

  readonly rangeError = computed(() => {
    const to = this.to();
    if (!isDay(to) || to < firstDay || to > this.today()) return 'Zadejte den mezi 1. 1. 2000 a dneškem.';
    if (this.period() !== 'custom') return undefined;
    const from = this.customFrom();
    if (!isDay(from) || from < firstDay) return 'Zadejte den Od od 1. 1. 2000.';
    return from > to ? 'Den Od musí být nejpozději v den Do.' : undefined;
  });

  /** The history query, once the selection is known and valid; the untagged portfolios need the accounts too. */
  readonly params = computed<GetInvestmentHistoryParams | undefined>(() => {
    const checked = this.checked();
    const accountsKnown = this.accounts.hasValue() || this.accounts.error() !== undefined;
    const tagsKnown = this.tags.hasValue() || this.tags.error() !== undefined;
    if (checked.size === 0 || this.rangeError() || !accountsKnown || !tagsKnown) return undefined;
    const range = periodRange(this.period(), this.to(), this.customFrom());
    if (this.mode() === 'tags')
      return { ...range, tagIds: [...checked].filter((id) => id !== untaggedId), untagged: checked.has(untaggedId) };
    const all = checked.size === this.allIds().length;
    return { ...range, ...(all ? {} : { portfolioIds: [...checked] }) };
  });

  readonly summary = computed(() => {
    const byTags = this.mode() === 'tags';
    const total = byTags ? this.allTagIds().length : this.allIds().length;
    const count = this.checked().size;
    const tagWord = byTags ? ` ${plural(total, 'štítku', 'štítků', 'štítků')}` : '';
    if (count === total)
      return byTags ? `vše, ${formatCount(total)} ${plural(total, 'štítek', 'štítky', 'štítků')}` : 'vše';
    return count === 0 ? 'nic' : `${formatCount(count)} z ${formatCount(total)}${tagWord}`;
  });
  readonly portfolioCount = computed(() => {
    const count = this.selectedPortfolios().size;
    return `${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}`;
  });

  /** A "Ke dni" left out of the address follows today. */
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

  /** A custom period starts at `start`, where the period before it started. */
  choosePeriod(period: Period, start: string | undefined): void {
    const filter = this.pending ?? this.filter();
    const from = filter.from;
    this.update({ period, from: period === 'custom' && filter.period !== 'custom' ? (start ?? from) : from });
  }

  chooseFrom(from: string): void {
    this.update({ from });
  }

  chooseTo(to: string): void {
    this.update({ to: to === this.today() ? undefined : to });
  }

  /** Writes the mode and its checks; all checked or the default mode leaves them out of the address. */
  choose(mode: Mode, checked: ReadonlySet<string>): void {
    const all = checked.size === (mode === 'tags' ? this.allTagIds() : this.allIds()).length;
    this.update({
      mode: mode === 'portfolios' && (this.hasTags() || !all) ? mode : undefined,
      ...(mode === 'tags' ? { tags: all ? undefined : checked } : { portfolios: all ? undefined : checked }),
    });
  }

  /** A change made before the address took the previous one builds on it. */
  private update(changes: Partial<Filter>): void {
    const next = { ...(this.pending ?? this.filter()), ...changes };
    this.pending = next;
    void this.router
      .navigate([], { relativeTo: this.route, queryParams: filterParams(next), replaceUrl: true })
      .finally(() => {
        if (this.pending === next) this.pending = undefined;
      });
  }
}

/** The checked ones of `ids`: all without a list, else the listed ones that still exist. */
function checkedOf(ids: readonly string[], listed: ReadonlySet<string> | undefined): ReadonlySet<string> {
  return new Set(listed ? ids.filter((id) => listed.has(id)) : ids);
}
