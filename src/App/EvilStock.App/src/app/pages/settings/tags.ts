import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { form, FormField, FormRoot, required, schema, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { TagsService, listAccountsResource, listTagsResource } from '../../api/generated';
import type { TagItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { CheckTree, leafIds } from '../../ui/check-tree/check-tree';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { Field } from '../../ui/field/field';
import { formatCount, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Spinner } from '../../ui/spinner/spinner';
import { selectionTree } from '../overview/selection-tree';

const nameMaxLength = 50;

interface NameForm {
  name: string;
}

/** What one tag's row shows instead of its actions; one row at a time. */
type Editing =
  { tagId: string; mode: 'portfolios'; checked: ReadonlySet<string> } | { tagId: string; mode: 'rename' | 'delete' };

const nameRules = schema<NameForm>((path) => {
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
});

@Component({
  selector: 'app-tags',
  imports: [Alert, Button, Card, CheckTree, EmptyState, Field, FormField, FormRoot, Icon, InputFrame, Spinner],
  templateUrl: './tags.html',
  styleUrl: './tags.css',
})
export class Tags {
  private readonly tagsService = inject(TagsService);

  protected readonly tags = listTagsResource();
  protected readonly accounts = listAccountsResource();
  protected readonly tree = computed(() => selectionTree(this.accounts.hasValue() ? this.accounts.value() : []));
  private readonly portfolioNames = computed(() => {
    const names = new Map<string, string>();
    for (const account of this.accounts.hasValue() ? this.accounts.value() : [])
      for (const portfolio of account.portfolios) names.set(portfolio.id, portfolio.name);
    return names;
  });

  protected readonly editing = signal<Editing | undefined>(undefined);
  protected readonly busy = signal(false);
  protected readonly failure = signal<string | undefined>(undefined);

  private readonly createModel = signal<NameForm>({ name: '' });

  protected readonly createForm = form(this.createModel, nameRules, {
    submission: {
      action: async (field) => {
        this.failure.set(undefined);
        try {
          await firstValueFrom(this.tagsService.createTag({ name: field().value().name }));
        } catch (error) {
          const message =
            error instanceof HttpErrorResponse && error.status === 409
              ? 'Štítek s tímto názvem už existuje.'
              : 'Štítek se nepodařilo založit. Zkuste to znovu.';
          return { fieldTree: field.name, kind: 'server', message };
        }

        field().reset({ name: '' });
        this.tags.reload();
        return undefined;
      },
    },
  });

  private readonly renameModel = signal<NameForm>({ name: '' });

  protected readonly renameForm = form(this.renameModel, nameRules, {
    submission: {
      action: async (field) => {
        const editing = this.editing();
        if (editing?.mode !== 'rename') return undefined;
        try {
          await firstValueFrom(this.tagsService.renameTag(editing.tagId, { name: field().value().name }));
        } catch (error) {
          const status = error instanceof HttpErrorResponse ? error.status : 0;
          if (status === 404) {
            this.closeGone();
            return undefined;
          }
          const message = status === 409 ? 'Štítek s tímto názvem už existuje.' : 'Štítek se nepodařilo přejmenovat.';
          return { fieldTree: field.name, kind: 'server', message };
        }

        this.editing.set(undefined);
        this.tags.reload();
        return undefined;
      },
    },
  });

  protected tagCount(count: number): string {
    return `${formatCount(count)} ${plural(count, 'štítek', 'štítky', 'štítků')}`;
  }

  /** The count and the names of the tag's portfolios. */
  protected portfolios(tag: TagItem): string {
    const count = tag.portfolioIds.length;
    if (count === 0) return 'Žádné portfolio';
    const counted = `${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}`;
    if (!this.accounts.hasValue()) return counted;
    const names = tag.portfolioIds.map((id) => this.portfolioNames().get(id) ?? '').filter((name) => name !== '');
    return `${counted}: ${names.join(', ')}`;
  }

  protected isEditing(tagId: string, mode: Editing['mode']): boolean {
    const editing = this.editing();
    return editing?.tagId === tagId && editing.mode === mode;
  }

  protected checkedOf(tagId: string): ReadonlySet<string> {
    const editing = this.editing();
    return editing?.tagId === tagId && editing.mode === 'portfolios' ? editing.checked : new Set();
  }

  protected togglePortfolios(tag: TagItem): void {
    this.failure.set(undefined);
    this.editing.set(
      this.isEditing(tag.id, 'portfolios')
        ? undefined
        : { tagId: tag.id, mode: 'portfolios', checked: new Set(tag.portfolioIds) },
    );
  }

  protected check(tagId: string, checked: ReadonlySet<string>): void {
    this.editing.set({ tagId, mode: 'portfolios', checked });
  }

  protected startRename(tag: TagItem): void {
    this.failure.set(undefined);
    this.renameForm().reset({ name: tag.name });
    this.editing.set({ tagId: tag.id, mode: 'rename' });
  }

  protected confirmDelete(tagId: string): void {
    this.failure.set(undefined);
    this.editing.set({ tagId, mode: 'delete' });
  }

  protected async savePortfolios(): Promise<void> {
    const editing = this.editing();
    if (editing?.mode !== 'portfolios' || this.busy() || !this.accounts.hasValue()) return;
    // Only portfolios the tree offers; the tree holds account and platform ids besides.
    const portfolioIds = leafIds(this.tree()).filter((id) => editing.checked.has(id));
    await this.run('Portfolia štítku se nepodařilo uložit.', () =>
      firstValueFrom(this.tagsService.setTagPortfolios(editing.tagId, { portfolioIds })),
    );
  }

  protected async deleteTag(): Promise<void> {
    const editing = this.editing();
    if (editing?.mode !== 'delete' || this.busy()) return;
    await this.run('Štítek se nepodařilo smazat.', () => firstValueFrom(this.tagsService.deleteTag(editing.tagId)));
  }

  /** Runs a write of the edited row; a tag gone meanwhile leaves the list. */
  private async run(message: string, write: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.failure.set(undefined);
    try {
      await write();
      this.editing.set(undefined);
      this.tags.reload();
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 404) this.closeGone();
      else this.failure.set(message);
    } finally {
      this.busy.set(false);
    }
  }

  private closeGone(): void {
    this.editing.set(undefined);
    this.failure.set('Štítek už neexistuje.');
    this.tags.reload();
  }
}
