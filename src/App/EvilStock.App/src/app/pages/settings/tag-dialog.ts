import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { form, FormField, FormRoot, required, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { TagsService } from '../../api/generated';
import type { TagItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { CheckTree, type CheckTreeNode, filterNodes, leafIds } from '../../ui/check-tree/check-tree';
import { Dialog } from '../../ui/dialog/dialog';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { Field } from '../../ui/field/field';
import { formatCount } from '../../ui/format';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Spinner } from '../../ui/spinner/spinner';

const nameMaxLength = 50;

/** The tag the dialog edits, or a new one. */
export type TagEdit = TagItem | 'new';

interface NameForm {
  name: string;
}

/** Creates a tag, or renames one and sets its portfolios, in one save. */
@Component({
  selector: 'app-tag-dialog',
  imports: [Alert, Button, CheckTree, Dialog, EmptyState, Field, FormField, FormRoot, InputFrame, Spinner],
  templateUrl: './tag-dialog.html',
  styleUrl: './tag-dialog.css',
})
export class TagDialog {
  private readonly tagsService = inject(TagsService);

  /** The tag being edited; none keeps the dialog closed. */
  readonly edit = model<TagEdit | undefined>();
  /** The portfolios to choose from; none while they load. */
  readonly tree = input<readonly CheckTreeNode[]>();
  readonly saved = output();
  /** The user asks to delete the edited tag. */
  readonly deleteRequested = output<TagItem>();
  /** The edited tag no longer exists. */
  readonly gone = output();

  protected readonly existing = computed(() => {
    const edit = this.edit();
    return edit === 'new' ? undefined : edit;
  });
  protected readonly checked = signal<ReadonlySet<string>>(new Set());
  protected readonly query = signal('');
  protected readonly shownTree = computed(() => filterNodes(this.tree() ?? [], this.query()));
  private readonly portfolioIds = computed(() => leafIds(this.tree() ?? []));
  protected readonly countText = computed(() => {
    const ids = this.portfolioIds();
    const count = ids.filter((id) => this.checked().has(id)).length;
    return `${formatCount(count)} z ${formatCount(ids.length)} vybráno`;
  });
  protected readonly failed = signal(false);

  private readonly model = signal<NameForm>({ name: '' });
  /** The tag as this opening saved it, so that a retry after a failed portfolio step does not create it again. */
  private readonly stored = signal<{ id: string; name: string } | undefined>(undefined);

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.name, { message: 'Zadejte název štítku.' });
      validate(path.name, ({ value }) =>
        value() !== '' && value().trim() === ''
          ? { kind: 'blank', message: 'Název nesmí obsahovat jen mezery.' }
          : undefined,
      );
      validate(path.name, ({ value }) =>
        value().trim().length > nameMaxLength
          ? { kind: 'maxLength', message: `Název může mít nejvýše ${String(nameMaxLength)} znaků.` }
          : undefined,
      );
    },
    {
      submission: {
        action: async (field) => {
          const edit = this.edit();
          if (edit === undefined || this.tree() === undefined) return undefined;
          this.failed.set(false);
          const name = field().value().name;
          // Only portfolios the tree offers; the tree holds account and platform ids besides.
          const portfolioIds = this.portfolioIds().filter((id) => this.checked().has(id));

          const stored = this.stored() ?? (edit === 'new' ? undefined : { id: edit.id, name: edit.name });
          const nameChanged = stored?.name !== name;
          let tagId: string;
          try {
            if (stored === undefined) ({ id: tagId } = await firstValueFrom(this.tagsService.createTag({ name })));
            else {
              tagId = stored.id;
              if (name !== stored.name) await firstValueFrom(this.tagsService.renameTag(tagId, { name }));
            }
            this.stored.set({ id: tagId, name });
          } catch (error) {
            const status = error instanceof HttpErrorResponse ? error.status : 0;
            if (status === 404) {
              this.closeGone();
              return undefined;
            }
            const message =
              status === 409 ? 'Štítek s tímto názvem už existuje.' : 'Štítek se nepodařilo uložit. Zkuste to znovu.';
            return { fieldTree: field.name, kind: 'server', message };
          }

          const portfoliosChanged =
            edit === 'new' ? portfolioIds.length > 0 : !sameIds(portfolioIds, edit.portfolioIds);
          try {
            if (portfoliosChanged) await firstValueFrom(this.tagsService.setTagPortfolios(tagId, { portfolioIds }));
          } catch (error) {
            if (error instanceof HttpErrorResponse && error.status === 404) this.closeGone();
            else {
              this.failed.set(true);
              // The list shows the tag created or renamed before the failure.
              if (nameChanged) this.saved.emit();
            }
            return undefined;
          }

          this.edit.set(undefined);
          if (nameChanged || portfoliosChanged) this.saved.emit();
          return undefined;
        },
      },
    },
  );

  constructor() {
    // Every opening starts from the tag as saved.
    effect(() => {
      const edit = this.edit();
      untracked(() => {
        this.form().reset({ name: edit === 'new' || edit === undefined ? '' : edit.name });
        this.checked.set(new Set(edit === 'new' || edit === undefined ? [] : edit.portfolioIds));
        this.query.set('');
        this.failed.set(false);
        this.stored.set(undefined);
      });
    });
  }

  protected search(event: Event): void {
    if (event.target instanceof HTMLInputElement) this.query.set(event.target.value);
  }

  protected close(open: boolean): void {
    if (!open && !this.form().submitting()) this.edit.set(undefined);
  }

  protected askDelete(tag: TagItem): void {
    this.edit.set(undefined);
    this.deleteRequested.emit(tag);
  }

  private closeGone(): void {
    this.edit.set(undefined);
    this.gone.emit();
  }
}

function sameIds(left: readonly string[], right: readonly string[]): boolean {
  const known = new Set(right);
  return left.length === known.size && left.every((id) => known.has(id));
}
