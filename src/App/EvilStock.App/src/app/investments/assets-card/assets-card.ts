import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { getAssetHoldingsResource } from '../../api/generated';
import type { AssetHoldingItem, AssetHoldingsItem, GetAssetHoldingsParams } from '../../api/generated/model';
import { AssetKind } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { ChipOption, Chips } from '../../ui/chips/chips';
import { Sort } from '../../ui/data-list/sort';
import { EmptyState } from '../../ui/empty-state/empty-state';
import { formatCount, plural } from '../../ui/format';
import { Spinner } from '../../ui/spinner/spinner';
import { Switch } from '../../ui/switch/switch';
import { AssetsTable } from '../assets-table/assets-table';
import { IconName } from '../../ui/icon/icons';
import { AssetGroup, compareCurrencies, cryptoCurrency } from '../filter';
import { Selection } from '../selection';

const assetGroups: Record<AssetKind, AssetGroup> = {
  [AssetKind.Stock]: 'securities',
  [AssetKind.Fund]: 'securities',
  [AssetKind.Crypto]: 'crypto',
  [AssetKind.Currency]: 'cash',
};

const assetGroupChips: readonly ChipOption<AssetGroup>[] = [
  { value: 'securities', label: 'Akcie a ETF', icon: 'chart-candle' },
  { value: 'crypto', label: 'Krypto', icon: 'coin' },
  { value: 'cash', label: 'Hotovost', icon: 'wallet' },
];

const currencyIcons: Record<string, IconName> = {
  CZK: 'currency-krone-czech',
  EUR: 'currency-euro',
  USD: 'currency-dollar',
  GBP: 'currency-pound',
  [cryptoCurrency]: 'currency-bitcoin',
};

/** The currency filter's value of an asset: the code of its currency or `crypto`; none for an asset without a currency. */
const currencyOf = (asset: AssetHoldingItem) => (asset.currency === 'Crypto' ? cryptoCurrency : asset.currency);

/** An asset of which no piece is held. */
const isSold = (asset: AssetHoldingItem) => Math.abs(asset.quantity) < 1e-9;

/** The assets of a query in a card, filtered by kind and without the sold ones unless asked; projected `cardActions` join the card's. */
@Component({
  selector: 'app-assets-card',
  imports: [Alert, AssetsTable, BusyOverlay, Button, Card, Chips, EmptyState, Spinner, Switch],
  template: `
    <app-card [heading]="heading()" icon="coins" [subtitle]="subtitle() ?? count()" [flush]="true">
      <app-switch cardActions [(checked)]="hideSold">
        Skrýt prodaná <span class="count">({{ soldCount() }})</span>
      </app-switch>
      <ng-container ngProjectAs="[cardActions]"><ng-content select="[cardActions]" /></ng-container>
      <div class="filters">
        <app-chips
          label="Druh aktiva"
          [options]="kindChips()"
          [allCount]="allAssets().length"
          [value]="selection.kinds()"
          (valueChange)="selection.chooseKinds($event)"
        />
        @if (currencyChips().length > 1) {
          <div class="currencies">
            <span class="label" aria-hidden="true">Měna</span>
            <app-chips
              label="Měna"
              [options]="currencyChips()"
              [allCount]="allAssets().length"
              [value]="currencies()"
              (valueChange)="selection.chooseCurrencies($event)"
            />
          </div>
        }
      </div>
      @if (holdings.error()) {
        <app-alert class="error" tone="error">
          Aktiva se nepodařilo načíst.
          <button appButton type="button" icon="refresh" variant="ghost" [small]="true" (click)="holdings.reload()">
            Zkusit znovu
          </button>
        </app-alert>
      } @else if (!data()) {
        <app-spinner text="Počítám aktiva…" [block]="true" />
      } @else if (shownAssets().length === 0) {
        <app-empty-state icon="coins" text="Výběru a filtru neodpovídá žádné aktivum." />
      } @else {
        <app-busy-overlay [busy]="holdings.isLoading()" [flush]="true">
          <app-assets-table
            [label]="heading()"
            [assets]="shownAssets()"
            [total]="total()"
            [linkParams]="selection.linkParams()"
            [(sort)]="sort"
          />
        </app-busy-overlay>
      }
    </app-card>
  `,
  styleUrl: './assets-card.css',
})
export class AssetsCard {
  /** Whose assets; none while it is not known. */
  readonly query = input.required<GetAssetHoldingsParams | undefined>();
  /** The value of the whole, of which each asset has a share. */
  readonly total = input.required<number>();
  readonly heading = input('Aktiva');
  readonly subtitle = input<string>();

  protected readonly selection = inject(Selection);
  protected readonly holdings = getAssetHoldingsResource(this.query);
  /** The assets; the last ones stay while the next ones load. */
  protected readonly data = linkedSignal<AssetHoldingsItem | undefined, AssetHoldingsItem | undefined>({
    source: () => (this.holdings.hasValue() ? this.holdings.value() : undefined),
    computation: (value, previous) => value ?? previous?.value,
  });
  protected readonly allAssets = computed(() => this.data()?.assets ?? []);
  protected readonly hideSold = signal(true);
  protected readonly soldCount = computed(() => this.allAssets().filter(isSold).length);
  protected readonly sort = signal<Sort>({ column: 'value', direction: 'descending' });
  protected readonly kindChips = computed(() =>
    assetGroupChips.map((chip) => ({
      ...chip,
      count: this.allAssets().filter((asset) => assetGroups[asset.kind] === chip.value).length,
    })),
  );
  protected readonly currencyChips = computed<ChipOption<string>[]>(() =>
    [...new Set(this.allAssets().map(currencyOf))]
      .filter((currency) => currency !== undefined && currency !== null)
      .sort(compareCurrencies)
      .map((currency) => ({
        value: currency,
        label: currency === cryptoCurrency ? 'Krypto' : currency,
        icon: currencyIcons[currency] ?? 'currency',
        count: this.allAssets().filter((asset) => currencyOf(asset) === currency).length,
      })),
  );
  /** The checked currencies the assets have; a currency of the address no asset has is not used. */
  protected readonly currencies = computed<ReadonlySet<string>>(
    () =>
      new Set(
        this.currencyChips()
          .filter((chip) => this.selection.currencies().has(chip.value))
          .map((chip) => chip.value),
      ),
  );
  protected readonly shownAssets = computed(() => {
    const kinds = this.selection.kinds();
    const currencies = this.currencies();
    return this.allAssets().filter(
      (asset) =>
        !(this.hideSold() && isSold(asset)) &&
        (kinds.size === 0 || kinds.has(assetGroups[asset.kind])) &&
        (currencies.size === 0 || currencies.has(currencyOf(asset) ?? '')),
    );
  });
  protected readonly count = computed(() => {
    const count = this.shownAssets().length;
    return `${formatCount(count)} ${plural(count, 'aktivum', 'aktiva', 'aktiv')}, nákupní cena jako vážený průměr`;
  });
}
