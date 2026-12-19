import { Component, computed, inject, signal } from '@angular/core';
import { Button } from '../ui/button/button';
import { Icon } from '../ui/icon/icon';
import { Sheet } from '../ui/sheet/sheet';
import { Mode } from './filter';
import { Selection } from './selection';
import { SelectionPanel } from './selection-panel';

/**
 * The mode switch and selection panel. On a desktop they lie in the page and a change applies at once; on
 * a phone a button opens them in a sheet, where a draft applies on confirming.
 */
@Component({
  selector: 'app-selection-picker',
  imports: [Button, Icon, SelectionPanel, Sheet],
  templateUrl: './selection-picker.html',
  styleUrl: './selection-picker.css',
})
export class SelectionPicker {
  protected readonly selection = inject(Selection);

  protected readonly sheetOpen = signal(false);
  protected readonly draft = signal<ReadonlySet<string>>(new Set());
  private readonly draftMode = signal<Mode>('tags');
  /** The mode and checks shown: in the open sheet its draft. */
  protected readonly mode = computed(() => (this.sheetOpen() ? this.draftMode() : this.selection.mode()));
  protected readonly checked = computed(() => (this.sheetOpen() ? this.draft() : this.selection.checked()));
  /** The number of portfolios the applied selection holds. */
  protected readonly count = computed(
    () => this.selection.selectedPortfolios(this.selection.mode(), this.selection.checked()).size,
  );

  protected chooseMode(mode: Mode): void {
    const checked = mode === 'tags' ? this.selection.checkedTags() : this.selection.checkedPortfolios();
    if (this.sheetOpen()) {
      this.draftMode.set(mode);
      this.draft.set(checked);
    } else {
      this.selection.choose(mode, checked);
    }
  }

  protected check(checked: ReadonlySet<string>): void {
    if (this.sheetOpen()) this.draft.set(checked);
    else this.selection.choose(this.selection.mode(), checked);
  }

  protected openSheet(): void {
    this.draftMode.set(this.selection.mode());
    this.draft.set(this.selection.checked());
    this.sheetOpen.set(true);
  }

  protected apply(): void {
    this.selection.choose(this.draftMode(), this.draft());
    this.sheetOpen.set(false);
  }
}
