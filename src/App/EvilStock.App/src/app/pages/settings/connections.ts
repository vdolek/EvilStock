import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { SourceKeysService, listSourceKeysResource } from '../../api/generated';
import { KeySource, type SourceKeyItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Dialog } from '../../ui/dialog/dialog';
import { formatDateTime } from '../../ui/format';
import { PageHeader } from '../../ui/page-header/page-header';
import { Spinner } from '../../ui/spinner/spinner';
import { outcomeLabel } from '../import/run-labels';
import { settingsCrumbs } from './crumbs';
import { SourceKeyDialog } from './source-key-dialog';
import { sourceKeyTexts } from './source-key-texts';

type Check = 'checking' | 'accepted' | 'rejected' | 'unreachable' | 'failed';
interface Notice {
  source: KeySource;
  kind: 'saved' | 'deleted';
}

@Component({
  selector: 'app-connections',
  imports: [Alert, Badge, Button, Card, Dialog, PageHeader, SourceKeyDialog, Spinner],
  templateUrl: './connections.html',
  styleUrls: ['../page.css', './connections.css'],
})
export class Connections {
  private readonly sourceKeys = inject(SourceKeysService);

  protected readonly crumbs = settingsCrumbs;
  protected readonly texts = sourceKeyTexts;
  protected readonly trading212 = KeySource.Trading212;
  protected readonly formatDateTime = formatDateTime;
  protected readonly outcomeLabel = outcomeLabel;

  protected readonly keys = listSourceKeysResource();
  protected readonly encryption = computed(() => !this.keys.hasValue() || this.keys.value().encryptionConfigured);

  /** The source whose key the dialog asks for. */
  protected readonly editing = signal<KeySource | undefined>(undefined);
  protected readonly replacing = computed(() => this.item(this.editing())?.saved != null);
  /** The source whose key waits for a confirmed delete. */
  protected readonly confirming = signal<KeySource | undefined>(undefined);
  protected readonly deleting = signal(false);
  protected readonly deleteFailed = signal(false);
  protected readonly checks = signal<Partial<Record<KeySource, Check>>>({});
  protected readonly notice = signal<Notice | undefined>(undefined);

  protected hint(item: SourceKeyItem): string {
    return item.hint ? `•••• •••• ${item.hint}` : '•••• ••••';
  }

  protected edit(source: KeySource): void {
    this.notice.set(undefined);
    this.editing.set(source);
  }

  protected onSaved(source: KeySource): void {
    this.notice.set({ source, kind: 'saved' });
    this.forget(source);
    this.keys.reload();
  }

  protected confirm(source: KeySource): void {
    this.notice.set(undefined);
    this.deleteFailed.set(false);
    this.confirming.set(source);
  }

  protected closeDelete(open: boolean): void {
    if (!open && !this.deleting()) this.confirming.set(undefined);
  }

  protected async deleteKey(source: KeySource): Promise<void> {
    if (this.deleting()) return;
    this.deleting.set(true);
    this.deleteFailed.set(false);
    try {
      await firstValueFrom(this.sourceKeys.deleteSourceKey(source));
    } catch (error) {
      if (!(error instanceof HttpErrorResponse && error.status === 404)) {
        this.deleteFailed.set(true);
        return;
      }
    } finally {
      this.deleting.set(false);
    }
    this.confirming.set(undefined);
    this.notice.set({ source, kind: 'deleted' });
    this.forget(source);
    this.keys.reload();
  }

  protected async check(source: KeySource): Promise<void> {
    if (this.checks()[source] === 'checking') return;
    this.notice.set(undefined);
    this.setCheck(source, 'checking');
    try {
      await firstValueFrom(this.sourceKeys.checkSourceKey(source));
      this.setCheck(source, 'accepted');
    } catch (error) {
      const status = error instanceof HttpErrorResponse ? error.status : 0;
      this.setCheck(source, status === 422 ? 'rejected' : status === 502 ? 'unreachable' : 'failed');
      if (status === 404) this.keys.reload();
    }
  }

  private item(source: KeySource | undefined): SourceKeyItem | undefined {
    return this.keys.hasValue() ? this.keys.value().items.find((item) => item.source === source) : undefined;
  }

  private setCheck(source: KeySource, check: Check): void {
    this.checks.update((checks) => ({ ...checks, [source]: check }));
  }

  private forget(source: KeySource): void {
    this.checks.update((checks) => ({ ...checks, [source]: undefined }));
  }
}
