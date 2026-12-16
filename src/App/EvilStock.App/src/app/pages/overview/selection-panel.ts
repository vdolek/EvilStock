import { Component, computed, inject, input, linkedSignal, model, output } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { Platform } from '../../api/generated/model';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { CheckTree, CheckTreeNode, filterNodes, leafIds } from '../../ui/check-tree/check-tree';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Mode } from './filter';
import { Selection, portfolioCount } from './selection';
import { platformIcons, platformNames } from './selection-tree';

/**
 * The panel of the overview's selection: a search, the tags or the tree of portfolios to check, the selected
 * portfolios by platform and a way to clear the checks. Nothing checked selects everything.
 */
@Component({
  selector: 'app-selection-panel',
  imports: [NgTemplateOutlet, Badge, Button, CheckTree, EmptyState, Icon, InputFrame, Segmented],
  templateUrl: './selection-panel.html',
  styleUrl: './selection-panel.css',
})
export class SelectionPanel {
  protected readonly selection = inject(Selection);

  readonly mode = input.required<Mode>();
  readonly checked = model.required<ReadonlySet<string>>();
  readonly modeChange = output<Mode>();

  protected readonly modes: readonly SegmentedOption<Mode>[] = [
    { value: 'tags', label: 'Štítky', icon: 'tags' },
    { value: 'portfolios', label: 'Portfolia', icon: 'folders' },
  ];
  /** Every tag, "Bez štítku" included, or every portfolio. */
  protected readonly all = computed<ReadonlySet<string>>(
    () => new Set(this.mode() === 'tags' ? this.selection.allTagIds() : this.selection.allIds()),
  );

  /** The search, emptied by a change of the mode. */
  protected readonly query = linkedSignal({ source: this.mode, computation: () => '' });
  protected readonly searchLabel = computed(() =>
    this.mode() === 'tags' ? 'Hledat štítek' : 'Hledat portfolio nebo účet',
  );
  protected readonly badge = computed(() => {
    const checked = this.checked();
    if (checked.size === 0) return 'Vše';
    const total = this.mode() === 'tags' ? this.selection.allTagIds().length : this.selection.allIds().length;
    return `${formatCount(checked.size)} z ${formatCount(total)}`;
  });

  /** The platforms, each with how many of its portfolios are checked of all. */
  private readonly tree = computed<CheckTreeNode[]>(() =>
    this.selection.tree().map((platform) => {
      const leaves = leafIds([platform]);
      const checked = leaves.filter((id) => this.checked().has(id)).length;
      return { ...platform, detail: `${formatCount(checked)}/${formatCount(leaves.length)}` };
    }),
  );
  protected readonly nodes = computed(() => (this.mode() === 'tags' ? this.selection.tagNodes() : this.tree()));
  protected readonly found = computed(() => filterNodes(this.nodes(), this.query()).length > 0);

  private readonly selected = computed(() => this.selection.selectedPortfolios(this.mode(), this.checked()));
  protected readonly selectedCount = computed(() => portfolioCount(this.selected().size));
  /** Every platform with the number of its selected portfolios. */
  protected readonly platforms = computed(() => {
    const platformOf = this.selection.platforms();
    const selected = [...this.selected()];
    return Object.values(Platform).map((platform) => ({
      platform,
      icon: platformIcons[platform],
      name: platformNames[platform],
      count: selected.filter((id) => platformOf.get(id) === platform).length,
    }));
  });
  protected readonly checkedPlatforms = computed(() => this.selection.platformNames(this.checked()));
  protected readonly description = computed(() => this.selection.describe(this.mode(), this.checked()));

  protected readonly formatCount = formatCount;
  protected readonly nothing: ReadonlySet<string> = new Set();

  protected search(event: Event): void {
    if (event.target instanceof HTMLInputElement) this.query.set(event.target.value);
  }
}
