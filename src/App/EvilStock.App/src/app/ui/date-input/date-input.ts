import {
  Component,
  ElementRef,
  afterRenderEffect,
  computed,
  input,
  linkedSignal,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { autoUpdate, computePosition, flip, offset, shift, size } from '@floating-ui/dom';
import { Button } from '../button/button';
import { Calendar } from '../calendar/calendar';
import { formatDay } from '../format';
import { Icon } from '../icon/icon';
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
 * A day field written and shown as `9. 12. 2026` whatever the browser's language; its button opens `app-calendar`,
 * limited to `min` and `max`, floating under the field on a desktop and rising from the bottom edge on a phone. It
 * emits the API's form, or an empty string for text that is not a day. With `inputId` it is a form field of full
 * height inside an `app-field`.
 */
@Component({
  selector: 'app-date-input',
  imports: [Button, Calendar, Icon, InputFrame],
  templateUrl: './date-input.html',
  styleUrl: './date-input.css',
  host: {
    '[class.field]': 'inputId() !== undefined',
    '[class.open]': 'open()',
    '(document:pointerdown)': 'closeOutside($event)',
    '(document:keydown.escape)': 'escape($event)',
    '(document:focusin)': 'closeOnFocusOut($event)',
  },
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
  protected readonly panelId = `${this.ownId}-calendar`;
  protected readonly open = signal(false);
  private readonly frame = viewChild.required<InputFrame, ElementRef<HTMLElement>>(InputFrame, { read: ElementRef });
  private readonly opener = viewChild.required<ElementRef<HTMLButtonElement>>('opener');
  private readonly layer = viewChild.required<ElementRef<HTMLElement>>('layer');
  private readonly panel = viewChild<ElementRef<HTMLElement>>('panel');

  constructor() {
    // The calendar lies in the top layer, above a modal dialog and out of its overflow, so the page does not move.
    afterRenderEffect((onCleanup) => {
      const panel = this.panel()?.nativeElement;
      if (!panel) return;
      const frame = this.frame().nativeElement;
      const layer = this.layer().nativeElement;
      layer.showPopover();
      panel.focus();
      // The layer is the element that floats; the panel inside it scrolls when the viewport is too short.
      const stop = autoUpdate(frame, layer, () => {
        void computePosition(frame, layer, {
          strategy: 'fixed',
          placement: 'bottom-start',
          middleware: [
            offset(6),
            flip(),
            shift({ padding: 8, crossAxis: true }),
            size({
              padding: 8,
              apply: ({ availableHeight }) => {
                layer.style.setProperty('--calendar-available-height', `${String(availableHeight)}px`);
              },
            }),
          ],
        }).then(({ x, y }) => {
          layer.style.setProperty('--calendar-x', `${String(x)}px`);
          layer.style.setProperty('--calendar-y', `${String(y)}px`);
        });
      });
      onCleanup(() => {
        stop();
        layer.hidePopover();
        // A chosen day leaves with the calendar and takes the focus to the body; a click on another control keeps it.
        const active = layer.ownerDocument.activeElement;
        if (!active || active === layer.ownerDocument.body || layer.contains(active))
          this.opener().nativeElement.focus();
      });
    });
  }

  protected typed(text: string): void {
    const day = parseDay(text);
    this.text.set(day ? formatDay(day) : text);
    this.valueChange.emit(day ?? '');
  }

  protected chosen(day: string): void {
    this.open.set(false);
    this.valueChange.emit(day);
  }

  /** Escape closes the calendar alone, not a dialog around the field. */
  protected escape(event: Event): void {
    if (!this.open()) return;
    event.preventDefault();
    event.stopPropagation();
    this.open.set(false);
  }

  protected closeOutside(event: PointerEvent): void {
    if (this.open() && this.outside(event.target)) this.open.set(false);
  }

  /** Focus that leaves the calendar and its opener closes it, so Tab never reaches the controls behind it. */
  protected closeOnFocusOut(event: FocusEvent): void {
    if (this.open() && this.outside(event.target)) this.open.set(false);
  }

  private outside(target: EventTarget | null): boolean {
    return (
      target instanceof Node &&
      !this.opener().nativeElement.contains(target) &&
      !this.panel()?.nativeElement.contains(target)
    );
  }
}
