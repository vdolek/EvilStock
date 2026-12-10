import { Component, computed, input, model, signal } from '@angular/core';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';
import { formatBytes } from '../format';

/**
 * A place to drop a file, or up to `maxFiles` of them, with a button to pick them. A file larger than `maxBytes` is
 * refused here; the chosen files show with their size and a button to remove each.
 */
@Component({
  selector: 'app-file-drop',
  imports: [Button, Icon],
  templateUrl: './file-drop.html',
  styleUrl: './file-drop.css',
})
export class FileDrop {
  readonly files = model<readonly File[]>([]);
  readonly inputId = input.required<string>();
  readonly accept = input.required<string>();
  readonly maxBytes = input.required<number>();
  readonly maxFiles = input(1);
  /** What to drop, for a pointer that can drag. */
  readonly dropText = input.required<string>();
  /** What to pick, on a touch screen. */
  readonly pickText = input.required<string>();
  readonly hint = input.required<string>();
  /** A problem of the chosen files that the form found. */
  readonly error = input<string>();

  protected readonly refused = signal<string | undefined>(undefined);
  protected readonly dragging = signal(false);
  protected readonly multiple = computed(() => this.maxFiles() > 1);
  /** Another file can be added. */
  protected readonly open = computed(() => this.files().length < this.maxFiles());
  protected readonly formatBytes = formatBytes;

  protected picked(event: Event): void {
    const element = event.target as HTMLInputElement;
    this.choose([...(element.files ?? [])]);
    element.value = '';
  }

  protected dragOver(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(true);
  }

  protected dropped(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    this.choose([...(event.dataTransfer?.files ?? [])]);
  }

  protected remove(file: File): void {
    this.files.update((files) => files.filter((chosen) => chosen !== file));
  }

  private choose(picked: File[]): void {
    if (picked.length === 0) return;
    const large = picked.find((file) => file.size > this.maxBytes());
    if (large) {
      this.refused.set(`Soubor ${large.name} je větší než ${formatBytes(this.maxBytes())}.`);
      return;
    }
    const files = this.multiple() ? [...this.files(), ...picked] : picked.slice(0, 1);
    if (files.length > this.maxFiles()) {
      this.refused.set(`Najednou jde nahrát nejvýš ${String(this.maxFiles())} souborů.`);
      return;
    }
    this.refused.set(undefined);
    this.files.set(files);
  }
}
