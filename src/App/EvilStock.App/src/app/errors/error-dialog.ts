import { Component, DOCUMENT, computed, effect, inject, linkedSignal, untracked, viewChild } from '@angular/core';
import { BuildInfo } from '../shell/build-info';
import { Button } from '../ui/button/button';
import { copyText } from '../ui/clipboard/copy-text';
import { Dialog } from '../ui/dialog/dialog';
import { reportRows, reportText } from './error-report';
import { UnexpectedErrors } from './unexpected-errors';

const copiedShownFor = 2000;

/** Tells of an unexpected error and offers its details to copy; above any dialog already open. */
@Component({
  selector: 'app-error-dialog',
  imports: [Button, Dialog],
  templateUrl: './error-dialog.html',
  styleUrl: './error-dialog.css',
})
export class ErrorDialog {
  private readonly document = inject(DOCUMENT);
  private readonly errors = inject(UnexpectedErrors);
  private readonly build = inject(BuildInfo).build;

  protected readonly report = this.errors.report;
  protected readonly rows = computed(() => {
    const report = this.report();
    const userAgent = this.document.defaultView?.navigator.userAgent ?? '';
    return report ? reportRows(report, this.build()?.version, userAgent) : [];
  });
  protected readonly expanded = linkedSignal({ source: this.report, computation: () => false });
  protected readonly copied = linkedSignal<unknown, boolean | undefined>({
    source: this.report,
    computation: () => undefined,
  });

  private readonly dialog = viewChild.required(Dialog);

  constructor() {
    // Not a binding: a new error right after a close leaves the bound value unchanged, and the dialog closed.
    effect(() => {
      const shown = this.report() !== undefined;
      untracked(() => {
        this.dialog().open.set(shown);
      });
    });
  }

  protected openChanged(open: boolean): void {
    if (!open) this.errors.close();
  }

  protected reload(): void {
    this.document.location.reload();
  }

  protected async copy(): Promise<void> {
    this.copied.set(await copyText(reportText(this.rows(), this.report()?.stack)));
    setTimeout(() => {
      this.copied.set(undefined);
    }, copiedShownFor);
  }
}
