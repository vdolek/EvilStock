import { Component, input, model, signal } from '@angular/core';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';
import { formatBytes } from '../format';

/**
 * A place to drop one file, with a button to pick it. A larger file than `maxBytes` is refused here; the chosen
 * file shows with its size and a button to remove it.
 */
@Component({
  selector: 'app-file-drop',
  imports: [Button, Icon],
  templateUrl: './file-drop.html',
  styleUrl: './file-drop.css',
})
export class FileDrop {
  readonly file = model<File>();
  readonly inputId = input.required<string>();
  readonly accept = input.required<string>();
  readonly maxBytes = input.required<number>();
  /** What to drop, for a pointer that can drag. */
  readonly dropText = input.required<string>();
  /** What to pick, on a touch screen. */
  readonly pickText = input.required<string>();
  readonly hint = input.required<string>();
  /** A problem of the chosen file that the form found. */
  readonly error = input<string>();

  protected readonly tooLarge = signal<string | undefined>(undefined);
  protected readonly dragging = signal(false);
  protected readonly formatBytes = formatBytes;

  protected picked(event: Event): void {
    const element = event.target as HTMLInputElement;
    this.choose(element.files?.[0]);
    element.value = '';
  }

  protected dragOver(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(true);
  }

  protected dropped(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    this.choose(event.dataTransfer?.files[0]);
  }

  protected remove(): void {
    this.file.set(undefined);
  }

  private choose(file: File | undefined): void {
    if (!file) return;
    if (file.size > this.maxBytes()) {
      this.tooLarge.set(`Soubor ${file.name} je větší než ${formatBytes(this.maxBytes())}.`);
      this.file.set(undefined);
      return;
    }
    this.tooLarge.set(undefined);
    this.file.set(file);
  }
}
