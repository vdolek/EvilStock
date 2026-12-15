import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { UnpairedTransferItem } from '../../api/generated/model';
import { TransactionKind } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { Icon } from '../../ui/icon/icon';
import { formatCount, formatDate, formatDateTime, formatDay, plural } from '../../ui/format';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import type { Upload } from './account-upload';

const listed = 5;

interface Tile {
  label: string;
  value: number;
  detail?: string;
}

interface Transfers {
  paired: number;
  unpaired: readonly UnpairedTransferItem[];
  /** Portu transfers wait for another account's file; crypto ones for the other wallet. */
  otherAccount: boolean;
}

@Component({
  selector: 'app-upload-result',
  imports: [Alert, Button, Dialog, Icon, RouterLink, StatTile],
  templateUrl: './upload-result.html',
  styleUrl: './upload-result.css',
})
export class UploadResult {
  readonly upload = input.required<Upload>();
  readonly uploadAnother = output();
  readonly closed = output();

  protected readonly saved = computed(() => {
    const upload = this.upload();
    return upload.kind === 'saved' ? upload : undefined;
  });

  protected readonly rejected = computed(() => {
    const upload = this.upload();
    return upload.kind === 'rejected' ? upload.reason : undefined;
  });

  protected readonly heading = computed(() => (this.saved() ? 'Import je hotový' : 'Soubor se nenahrál'));

  /** An AnyCoin upload names no data day. */
  protected readonly dataDay = computed(() => this.saved()?.source !== 'AnyCoin');

  protected readonly stored = computed(() => ((this.saved()?.files ?? 1) > 1 ? 'Soubory uloženy' : 'Soubor uložen'));

  protected readonly tiles = computed((): readonly Tile[] => {
    const saved = this.saved();
    if (saved === undefined) return [];
    const portfolios = (names: string[]): Tile => ({
      label: 'Nová portfolia',
      value: names.length,
      detail: joined(names),
    });
    const assets = (symbols: string[]): Tile => ({
      label: 'Nová aktiva',
      value: symbols.length,
      detail: joined(symbols),
    });
    const known = (value: number): Tile => ({ label: 'Už známé', value, detail: 'přeskočeny' });
    switch (saved.source) {
      case 'Portu':
        return [
          { label: 'Nové transakce', value: saved.item.newTransactions },
          known(saved.item.knownTransactions),
          portfolios(saved.item.newPortfolios),
          assets(saved.item.newAssets),
        ];
      case 'Revolut':
        return [
          { label: 'Nové řádky', value: saved.item.newRows },
          known(saved.item.knownRows),
          assets(saved.item.newAssets),
        ];
      case 'Trezor':
        return [
          { label: 'Nové transakce', value: saved.item.newTransactions },
          known(saved.item.knownTransactions),
          portfolios(saved.item.newPortfolios),
          assets(saved.item.newAssets),
        ];
      case 'AnyCoin':
        return [
          { label: 'Nové nákupy', value: saved.item.newPurchases },
          known(saved.item.knownPurchases),
          { label: 'Spárované', value: saved.item.pairedPurchases, detail: 's příchodem do peněženky' },
          { label: 'Čekající', value: saved.item.waitingPurchases.length, detail: 'na příchod' },
        ];
    }
  });

  protected readonly transfers = computed((): Transfers | undefined => {
    const saved = this.saved();
    if (saved?.source === 'Portu' || saved?.source === 'Trezor') {
      const { pairedTransfers, unpairedTransfers } = saved.item;
      if (pairedTransfers === 0 && unpairedTransfers.length === 0) return undefined;
      return { paired: pairedTransfers, unpaired: unpairedTransfers, otherAccount: saved.source === 'Portu' };
    }
    return undefined;
  });

  protected readonly shownTransfers = computed(() => this.transfers()?.unpaired.slice(0, listed) ?? []);
  protected readonly moreTransfers = computed(
    () => (this.transfers()?.unpaired.length ?? 0) - this.shownTransfers().length,
  );

  protected readonly waiting = computed(() => {
    const saved = this.saved();
    return saved?.source === 'AnyCoin' ? saved.item.waitingPurchases : [];
  });

  protected readonly shownWarnings = computed(() => this.saved()?.item.warnings.slice(0, listed) ?? []);
  protected readonly moreWarnings = computed(
    () => (this.saved()?.item.warnings.length ?? 0) - this.shownWarnings().length,
  );

  protected readonly shownWaiting = computed(() => this.waiting().slice(0, listed));
  protected readonly moreWaiting = computed(() => this.waiting().length - this.shownWaiting().length);

  /** Sentences on the new assets a price source does not know. */
  protected readonly withoutPrice = computed((): readonly string[] => {
    const saved = this.saved();
    switch (saved?.source) {
      case 'Portu':
        return sentence(saved.item.newAssetsWithoutPriceSource, 'Fond', 'Fondy', traded);
      case 'Revolut':
        return sentence(saved.item.newAssetsWithoutPriceSource, 'Mince', 'Mince', traded);
      case 'Trezor':
        return sentence(saved.item.skippedTokens, 'Token', 'Tokeny', skipped);
      default:
        return [];
    }
  });

  protected readonly formatCount = formatCount;
  protected readonly formatDate = formatDate;
  protected readonly formatDateTime = formatDateTime;
  protected readonly formatDay = formatDay;
  protected readonly plural = plural;

  protected describeTransfer(transfer: UnpairedTransferItem): string {
    const day = formatDay(transfer.day);
    const counterparty = transfer.counterparty ?? 'neznámého portfolia';
    return transfer.kind === TransactionKind.TransferOut
      ? `${day}: převod ${transfer.symbol} z ${transfer.portfolio} do ${counterparty}`
      : `${day}: příchod ${transfer.symbol} do ${transfer.portfolio} z ${counterparty}`;
  }
}

interface Predicate {
  one: string;
  many: string;
}

const traded: Predicate = {
  one: 'nemá zdroj ceny. Oceňuje se cenou vlastních nákupů a prodejů.',
  many: 'nemají zdroj ceny. Oceňují se cenou vlastních nákupů a prodejů.',
};

const skipped: Predicate = {
  one: 'nemá zdroj ceny a neuložil se.',
  many: 'nemají zdroj ceny a neuložily se.',
};

function sentence(symbols: readonly string[], one: string, many: string, predicate: Predicate): readonly string[] {
  if (symbols.length === 0) return [];
  if (symbols.length === 1) return [`${one} ${symbols.join('')} ${predicate.one}`];
  const list =
    symbols.length > listed ? joined(symbols) : `${symbols.slice(0, -1).join(', ')} a ${symbols.at(-1) ?? ''}`;
  return [`${many} ${list} ${predicate.many}`];
}

/** The first names and how many more there are. */
function joined(names: readonly string[]): string {
  const shown = names.slice(0, listed).join(', ');
  const rest = names.length - listed;
  return rest > 0 ? `${shown} a ${plural(rest, 'další', 'další', 'dalších')} ${String(rest)}` : shown;
}
