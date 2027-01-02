import { Component, inject, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { listTrading212EventsResource, Trading212EventsService } from '../../api/generated';
import { CorporateEventKind, type Trading212EventItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Badge } from '../../ui/badge/badge';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { DataList } from '../../ui/data-list/data-list';
import { Dialog } from '../../ui/dialog/dialog';
import { formatDay, formatExactQuantity } from '../../ui/format';
import { Private } from '../../ui/private/private';
import { Trading212EventDialog } from './trading212-event-dialog';

/** What happened to one title: its symbol and the pieces, with the word that says which way they went. */
interface Leg {
  symbol: string;
  verb?: string;
  quantity?: string;
}

interface Row {
  item: Trading212EventItem;
  key: string;
  day: string;
  event: string;
  from?: Leg;
  to?: Leg;
}

/** The spin-offs and mergers the download leaves to the user; shown only when there is one. */
@Component({
  selector: 'app-trading212-events',
  imports: [Alert, Badge, Button, Card, DataList, Dialog, Private, Trading212EventDialog],
  templateUrl: './trading212-events.html',
  styleUrl: './trading212-events.css',
})
export class Trading212Events {
  private readonly events = inject(Trading212EventsService);

  /** After an event was entered, changed or taken back. */
  readonly changed = output();

  protected readonly resource = listTrading212EventsResource();

  protected readonly editing = signal<Trading212EventItem | undefined>(undefined);
  protected readonly deleting = signal<Trading212EventItem | undefined>(undefined);
  protected readonly removing = signal(false);
  protected readonly deleteFailed = signal(false);

  reload(): void {
    this.resource.reload();
  }

  protected rows(): Row[] {
    return this.resource.hasValue() ? this.resource.value().events.map(row) : [];
  }

  protected saved(): void {
    this.editing.set(undefined);
    this.reload();
    this.changed.emit();
  }

  protected askDelete(item: Trading212EventItem): void {
    this.deleteFailed.set(false);
    this.deleting.set(item);
  }

  protected async remove(id: string): Promise<void> {
    this.removing.set(true);
    try {
      await firstValueFrom(this.events.deleteTrading212Event(id));
      this.deleting.set(undefined);
      this.changed.emit();
    } catch {
      this.deleteFailed.set(true);
    }
    this.removing.set(false);
    this.reload();
  }
}

function row(item: Trading212EventItem): Row {
  const entry = item.entry;
  const entered = item.id != null;
  const merger = entry.kind === CorporateEventKind.Merger;
  const from = item.heldTitles.find((title) => title.assetId === entry.fromAssetId)?.symbol;
  const to = item.newTitles.find((title) => title.value === entry.toTitle)?.symbol;
  const pieces = (value: number | null | undefined) => (value == null ? undefined : `${formatExactQuantity(value)} ks`);

  return {
    item,
    key: entry.sourceKeys.join(),
    day: formatDay(item.day),
    event: merger ? 'Fúze' : 'Spin‑off',
    from: from ? { symbol: from, quantity: pieces(entry.fromQuantity), verb: to ? undefined : 'odepsáno' } : undefined,
    to: to
      ? { symbol: to, quantity: pieces(entry.toQuantity), verb: entered || from ? undefined : 'připsáno' }
      : undefined,
  };
}
