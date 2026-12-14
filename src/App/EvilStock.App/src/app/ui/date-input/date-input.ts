import { Component, ElementRef, computed, input, linkedSignal, output, viewChild } from '@angular/core';
import { Button } from '../button/button';
import { formatDay } from '../format';
import { InputFrame } from '../input-frame/input-frame';

const separator = String.raw`(?:\s*[.,/-]\s*|\s+)`;
const czechDay = new RegExp(String.raw`^(\d{1,2})${separator}(\d{1,2})${separator}(\d{4})$`);
let nextId = 0;

/** A day typed as `9. 12. 2026` in the API's form, `2026-12-09`; undefined when it is not a day of the calendar. */
export function parseDay(text: string): string | undefined {
  const match = czechDay.exec(text.trim());
  if (!match) return undefined;
  const [date, month, year] = match.slice(1).map(Number) as [number, number, number];
  const moment = new Date(Date.UTC(year, month - 1, date));
  if (moment.getUTCFullYear() !== year || moment.getUTCMonth() !== month - 1 || moment.getUTCDate() !== date) {
    return undefined;
  }
  return moment.toISOString().slice(0, 10);
}

/**
 * A day field written and shown as `9. 12. 2026` whatever the browser's language; its button opens the browser's
 * calendar, limited to `min` and `max`. It emits the API's form, or an empty string for text that is not a day.
 * With `inputId` it is a form field of full height inside an `app-field`.
 */
@Component({
  selector: 'app-date-input',
  imports: [Button, InputFrame],
  templateUrl: './date-input.html',
  styleUrl: './date-input.css',
  host: { '[class.field]': 'inputId() !== undefined' },
})
export class DateInput {
  readonly label = input.required<string>();
  /** The id of the input inside an `app-field`, whose label replaces the one inside. */
  readonly inputId = input<string>();
  readonly value = input.required<string>();
  readonly min = input<string>();
  readonly max = input<string>();
  readonly invalid = input(false);
  readonly describedBy = input<string>();
  readonly valueChange = output<string>();

  private readonly ownId = `date-input-${String(nextId++)}`;
  protected readonly id = computed(() => this.inputId() ?? this.ownId);
  /** Text that is not a day stays as typed. */
  protected readonly text = linkedSignal<string, string>({
    source: this.value,
    computation: (value, previous) => (value ? formatDay(value) : (previous?.value ?? '')),
  });
  private readonly field = viewChild.required<ElementRef<HTMLInputElement>>('field');
  private readonly picker = viewChild.required<ElementRef<HTMLInputElement>>('picker');

  protected typed(text: string): void {
    const day = parseDay(text);
    this.text.set(day ? formatDay(day) : text);
    this.valueChange.emit(day ?? '');
  }

  protected picked(day: string): void {
    if (day) this.valueChange.emit(day);
  }

  protected openPicker(): void {
    try {
      this.picker().nativeElement.showPicker();
    } catch {
      this.field().nativeElement.focus();
    }
  }
}
