import { Component, computed, input, signal } from '@angular/core';
import type { ImportRunItem } from '../../api/generated/model';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { Icon } from '../../ui/icon/icon';
import { formatDateTime, plural } from '../../ui/format';
import { moreWarnings, runNote, sourceLabel } from './run-labels';

/** The note of a run; a run with more warnings offers all of them in a dialog. */
@Component({
  selector: 'app-run-note',
  imports: [Button, Dialog, Icon],
  template: `
    {{ note() }}
    @if (more() > 0) {
      <button class="more" type="button" (click)="open.set(true)">
        a {{ more() }} {{ plural(more(), 'další', 'další', 'dalších') }}
      </button>
      <app-dialog heading="Varování běhu" icon="alert-triangle" [(open)]="open">
        <span dialogSubtitle>{{ label() ?? sourceLabel(run()) }} · {{ formatDateTime(run().started) }}</span>
        <ul class="warnings" aria-label="Varování">
          @for (warning of run().warnings; track $index) {
            <li><app-icon name="alert-triangle" />{{ warning }}</li>
          }
        </ul>
        <button dialogActions appButton type="button" icon="x" (click)="open.set(false)">Zavřít</button>
      </app-dialog>
    }
  `,
  styleUrl: './run-note.css',
})
export class RunNote {
  readonly run = input.required<ImportRunItem>();
  /** The run's source and account, where the caller names them. */
  readonly label = input<string>();

  protected readonly note = computed(() => runNote(this.run()));
  protected readonly more = computed(() => moreWarnings(this.run()));
  protected readonly open = signal(false);

  protected readonly plural = plural;
  protected readonly sourceLabel = sourceLabel;
  protected readonly formatDateTime = formatDateTime;
}
