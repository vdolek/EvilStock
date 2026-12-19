import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { TagsService, listAccountsResource, listTagsResource } from '../../api/generated';
import type { TagItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Tooltip } from '../../ui/tooltip/tooltip';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { Dialog } from '../../ui/dialog/dialog';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { PageHeader } from '../../ui/page-header/page-header';
import { Spinner } from '../../ui/spinner/spinner';
import { PortfolioNames } from '../../investments/names';
import { selectionTree } from '../../investments/selection-tree';
import { settingsCrumbs } from './crumbs';
import { TagDialog, type TagEdit } from './tag-dialog';

/** The names a row shows before it counts the rest. */
const shownNames = 6;

@Component({
  selector: 'app-tags',
  imports: [Alert, Button, Card, DataList, Dialog, EmptyState, Icon, PageHeader, Spinner, TagDialog, Tooltip],
  templateUrl: './tags.html',
  styleUrls: ['../page.css', './tags.css'],
})
export class Tags {
  private readonly tagsService = inject(TagsService);

  protected readonly crumbs = settingsCrumbs;
  protected readonly formatCount = formatCount;
  protected readonly tags = listTagsResource();
  protected readonly accounts = listAccountsResource();
  protected readonly tree = computed(() =>
    this.accounts.hasValue() ? selectionTree(this.accounts.value()) : undefined,
  );
  private readonly portfolioNames = computed(() => {
    const accounts = this.accounts.hasValue() ? this.accounts.value() : [];
    const shown = new PortfolioNames(accounts);
    const names = new Map<string, string>();
    for (const account of accounts)
      for (const portfolio of account.portfolios)
        names.set(portfolio.id, shown.portfolio(account.platform, account.name, portfolio.name).name);
    return names;
  });
  /** The portfolios no tag holds. */
  protected readonly untagged = computed(() => {
    if (!this.tags.hasValue() || !this.accounts.hasValue()) return [];
    const tagged = new Set(this.tags.value().flatMap((tag) => tag.portfolioIds));
    return [...this.portfolioNames()].filter(([id]) => !tagged.has(id)).map(([, name]) => name);
  });

  protected readonly editing = signal<TagEdit | undefined>(undefined);
  protected readonly confirming = signal<TagItem | undefined>(undefined);
  protected readonly deleting = signal(false);
  protected readonly deleteFailed = signal(false);
  protected readonly notice = signal<string | undefined>(undefined);

  protected names(tag: TagItem): readonly string[] {
    return tag.portfolioIds
      .map((id) => this.portfolioNames().get(id) ?? '')
      .filter((name) => name !== '')
      .slice(0, shownNames);
  }

  protected more(tag: TagItem): number {
    return Math.max(0, tag.portfolioIds.length - shownNames);
  }

  protected untaggedText(names: readonly string[]): string {
    const count = names.length;
    return `Bez štítku ${plural(count, 'zůstává', 'zůstávají', 'zůstává')} ${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}: ${names.join(', ')}.`;
  }

  protected open(edit: TagEdit): void {
    this.notice.set(undefined);
    this.editing.set(edit);
  }

  protected confirm(tag: TagItem): void {
    this.notice.set(undefined);
    this.deleteFailed.set(false);
    this.confirming.set(tag);
  }

  protected closeDelete(open: boolean): void {
    if (!open && !this.deleting()) this.confirming.set(undefined);
  }

  protected gone(): void {
    this.notice.set('Štítek už neexistuje.');
    this.tags.reload();
  }

  protected async deleteTag(tag: TagItem): Promise<void> {
    if (this.deleting()) return;
    this.deleting.set(true);
    this.deleteFailed.set(false);
    try {
      await firstValueFrom(this.tagsService.deleteTag(tag.id));
    } catch (error) {
      if (!(error instanceof HttpErrorResponse && error.status === 404)) {
        this.deleteFailed.set(true);
        return;
      }
    } finally {
      this.deleting.set(false);
    }
    this.confirming.set(undefined);
    this.tags.reload();
  }
}
