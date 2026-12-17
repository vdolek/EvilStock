import { Component, computed, inject, input, model, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Params } from '@angular/router';
import { AssetKind } from '../../api/generated/model';
import type { AssetHoldingItem, AssetPortfolioItem } from '../../api/generated/model';
import { DataList } from '../../ui/data-list/data-list';
import { Sort, SortValue, sortRows } from '../../ui/data-list/sort';
import { SortHeader } from '../../ui/data-list/sort-header';
import { SortOption, SortSelect } from '../../ui/data-list/sort-select';
import { formatCount, formatMoney, formatPercent, formatSignedMoney, formatUnitPrice, plural } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { Private } from '../../ui/private/private';
import { Quantity } from '../../ui/quantity/quantity';
import { Share } from '../../ui/share/share';
import { Trend } from '../../ui/trend/trend';
import { Selection } from '../selection';

export const assetKindNames: Record<AssetKind, string> = {
  [AssetKind.Stock]: 'Akcie',
  [AssetKind.Fund]: 'Fond',
  [AssetKind.Crypto]: 'Krypto',
  [AssetKind.Currency]: 'Hotovost',
};

const sortValues: Record<string, (asset: AssetHoldingItem) => SortValue> = {
  name: (asset) => asset.symbol,
  quantity: (asset) => asset.quantity,
  averageCost: (asset) => asset.averageCost,
  price: (asset) => asset.price,
  value: (asset) => asset.value,
  unrealized: (asset) => asset.unrealized,
  unrealizedShare: (asset) => unrealizedShare(asset),
  realized: (asset) => asset.realized,
};

/** The unrealized profit as a part of what the pieces held cost. */
export function unrealizedShare(asset: { unrealized?: number | null; cost?: number | null }): number | undefined {
  return asset.unrealized !== null && asset.unrealized !== undefined && asset.cost
    ? asset.unrealized / asset.cost
    : undefined;
}

/**
 * The sortable table of assets over the selected portfolios, each with its share of the selection's value; an asset
 * held in more than one portfolio opens into its portfolios.
 */
@Component({
  selector: 'app-assets-table',
  imports: [DataList, Icon, Private, Quantity, RouterLink, Share, SortHeader, SortSelect, Trend],
  templateUrl: './assets-table.html',
  styleUrl: './assets-table.css',
})
export class AssetsTable {
  private readonly selection = inject(Selection);

  readonly assets = input.required<readonly AssetHoldingItem[]>();
  readonly label = input('Aktiva');
  /** The selection's value, the whole of each share. */
  readonly total = input.required<number>();
  readonly sort = model.required<Sort>();
  /** The selection and period an asset's detail opens with; without them a row leads nowhere. */
  readonly linkParams = input<Params>();

  protected readonly open = signal<ReadonlySet<string>>(new Set());

  protected readonly rows = computed(() => {
    const sort = this.sort();
    return sortRows(this.assets(), sort.direction, sortValues[sort.column] ?? sortValues['value']);
  });
  protected readonly sortOptions: SortOption[] = [
    { column: 'value', label: 'Hodnota', first: 'descending' },
    { column: 'unrealized', label: 'Nerealizovaný (Kč)', first: 'descending' },
    { column: 'unrealizedShare', label: 'Nerealizovaný %', first: 'descending' },
    { column: 'realized', label: 'Realizovaný (Kč)', first: 'descending' },
    { column: 'quantity', label: 'Kusy', first: 'descending' },
    { column: 'averageCost', label: 'Průměrná nákupní cena', first: 'descending' },
    { column: 'price', label: 'Cena', first: 'descending' },
    { column: 'name', label: 'Aktivum', first: 'ascending' },
  ];

  protected readonly kindNames = assetKindNames;
  protected readonly formatMoney = formatMoney;
  protected readonly formatSignedMoney = formatSignedMoney;
  protected readonly formatPercent = formatPercent;
  protected readonly formatUnitPrice = formatUnitPrice;
  protected readonly unrealizedShare = unrealizedShare;

  /** Whether the row leads to the asset's detail; cash has none. */
  protected linked(asset: AssetHoldingItem): boolean {
    return this.linkParams() !== undefined && asset.kind !== AssetKind.Currency;
  }

  protected share(asset: AssetHoldingItem): number {
    return this.total() > 0 && asset.value ? asset.value / this.total() : 0;
  }

  /** The portfolio of a row unfolded from an asset. */
  protected partName(part: AssetPortfolioItem): string {
    return this.selection.names().portfolio(part.platform, part.account, part.name).short;
  }

  protected where(asset: AssetHoldingItem): string {
    const count = asset.portfolios.length;
    return `${assetKindNames[asset.kind]} · ${formatCount(count)} ${plural(count, 'portfolio', 'portfolia', 'portfolií')}`;
  }

  protected toggle(asset: AssetHoldingItem): void {
    const open = new Set(this.open());
    if (!open.delete(asset.key)) open.add(asset.key);
    this.open.set(open);
  }
}
