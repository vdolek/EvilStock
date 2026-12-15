import { Component, DOCUMENT, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button } from '../../ui/button/button';
import { CheckTree, checkState, filterNodes } from '../../ui/check-tree/check-tree';
import { Chip } from '../../ui/chip/chip';
import { DateInput } from '../../ui/date-input/date-input';
import { formatCount, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Popover } from '../../ui/popover/popover';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Sheet } from '../../ui/sheet/sheet';
import { Mode } from './filter';
import { Period, firstDay, periodRange } from './period';
import { Selection } from './selection';

/**
 * The bar of the overview's selection, period and day. Tag chips apply at once on a desktop; the portfolio picker
 * and, on a phone, the sheet edit a draft, which applies on confirming.
 */
@Component({
  selector: 'app-overview-filter',
  imports: [Button, CheckTree, Chip, DateInput, Icon, InputFrame, Popover, RouterLink, Segmented, Sheet],
  templateUrl: './overview-filter.html',
  styleUrl: './overview-filter.css',
  host: { role: 'region', 'aria-label': 'Výběr a období' },
})
export class OverviewFilter {
  private readonly document = inject(DOCUMENT);
  protected readonly selection = inject(Selection);

  /** The first day of the data shown, where a custom period after "Od začátku" starts. */
  readonly start = input<string>();

  protected readonly emptySet: ReadonlySet<string> = new Set();
  protected readonly firstDay = firstDay;
  protected readonly periods: readonly SegmentedOption<Period>[] = [
    { value: 'start', label: 'Od začátku' },
    { value: 'year', label: 'Letos' },
    { value: 'months12', label: '12 měsíců' },
    { value: 'months3', label: '3 měsíce' },
    { value: 'month', label: 'Měsíc' },
    { value: 'custom', label: 'Vlastní' },
  ];
  protected readonly modes: readonly SegmentedOption<Mode>[] = [
    { value: 'tags', label: 'Štítky', icon: 'tags' },
    { value: 'portfolios', label: 'Portfolia', icon: 'folders' },
  ];

  protected readonly sheetOpen = signal(false);
  protected readonly pickerOpen = signal(false);
  private readonly editing = computed(() => this.sheetOpen() || this.pickerOpen());
  protected readonly draft = signal<ReadonlySet<string>>(new Set());
  private readonly draftMode = signal<Mode>('tags');
  protected readonly treeChecked = computed(() => (this.editing() ? this.draft() : this.selection.checked()));
  /** The mode the selection shows: on a phone the sheet's draft. */
  protected readonly selectionMode = computed(() => (this.sheetOpen() ? this.draftMode() : this.selection.mode()));
  protected readonly allTagsChecked = computed(
    () => checkState(this.selection.tagNodes(), this.treeChecked()) === 'checked',
  );
  protected readonly query = signal('');
  protected readonly allIds = computed<ReadonlySet<string>>(() => new Set(this.selection.allIds()));
  protected readonly shownTree = computed(() => filterNodes(this.selection.tree(), this.query()));
  protected readonly pickerLabel = computed(() => {
    const total = this.allIds().size;
    const count = this.treeChecked().size;
    const word = plural(total, 'portfolia', 'portfolií', 'portfolií');
    return count === total
      ? `Všech ${formatCount(total)} ${word}`
      : `${formatCount(count)} z ${formatCount(total)} ${word}`;
  });
  /** The platforms the checked portfolios belong to. */
  protected readonly checkedPlatforms = computed(() =>
    this.selection
      .tree()
      .filter((platform) => checkState([platform], this.selection.checkedPortfolios()) !== 'unchecked')
      .map((platform) => platform.label)
      .join(', '),
  );
  /** The outcome of copying the address, until the selection changes. */
  protected readonly copied = linkedSignal<unknown, 'copied' | 'failed' | undefined>({
    source: this.selection.params,
    computation: () => undefined,
  });

  protected choosePeriod(period: Period): void {
    const selection = this.selection;
    const start = periodRange(selection.period(), selection.to(), selection.customFrom()).from ?? this.start();
    selection.choosePeriod(period, start);
  }

  protected chooseMode(mode: Mode): void {
    const checked = mode === 'tags' ? this.selection.checkedTags() : this.selection.checkedPortfolios();
    if (this.sheetOpen()) {
      this.draftMode.set(mode);
      this.draft.set(checked);
    } else {
      this.pickerOpen.set(false);
      this.selection.choose(mode, checked);
    }
  }

  protected openSheet(): void {
    this.draftMode.set(this.selection.mode());
    this.draft.set(this.selection.checked());
    this.sheetOpen.set(true);
  }

  protected togglePicker(open: boolean): void {
    if (open) {
      this.draft.set(this.selection.checkedPortfolios());
      this.query.set('');
    }
    this.pickerOpen.set(open);
  }

  protected select(checked: ReadonlySet<string>): void {
    if (this.editing()) this.draft.set(checked);
    else this.apply(checked);
  }

  protected search(event: Event): void {
    if (event.target instanceof HTMLInputElement) this.query.set(event.target.value);
  }

  protected toggleTag(id: string): void {
    const next = new Set(this.treeChecked());
    if (!next.delete(id)) next.add(id);
    this.select(next);
  }

  protected toggleAllTags(): void {
    this.select(this.allTagsChecked() ? new Set() : new Set(this.selection.allTagIds()));
  }

  protected apply(checked: ReadonlySet<string>): void {
    this.selection.choose(this.selectionMode(), checked);
    this.sheetOpen.set(false);
    this.pickerOpen.set(false);
  }

  protected async copyLink(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.document.location.href);
      this.copied.set('copied');
    } catch {
      this.copied.set('failed');
    }
  }
}
