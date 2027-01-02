import { AssetKind, JournalGroup, JournalKind } from '../api/generated/model';
import type { ChipOption } from '../ui/chips/chips';
import { IconName } from '../ui/icon/icons';

export interface JournalLook {
  label: string;
  icon: IconName;
  /** The class of its colour in `styles/tones.css`. */
  tone: string;
}

const buy: JournalLook = { label: 'Nákup', icon: 'shopping-cart', tone: 'kind-buy' };
const sell: JournalLook = { label: 'Prodej', icon: 'cash-register', tone: 'kind-sell' };
const deposit: JournalLook = { label: 'Vklad', icon: 'transfer-in', tone: 'kind-deposit' };
const withdrawal: JournalLook = { label: 'Výběr', icon: 'transfer-out', tone: 'kind-withdrawal' };
const income = 'kind-income';
const neutral = 'kind-neutral';

export const kindLooks: Record<JournalKind, JournalLook> = {
  [JournalKind.Buy]: buy,
  [JournalKind.Sell]: sell,
  [JournalKind.Deposit]: deposit,
  [JournalKind.Withdrawal]: withdrawal,
  [JournalKind.Dividend]: { label: 'Dividenda', icon: 'gift', tone: income },
  [JournalKind.CapitalReturn]: { label: 'Navrácení kapitálu', icon: 'arrow-back-up', tone: income },
  [JournalKind.Interest]: { label: 'Úrok', icon: 'moneybag', tone: income },
  [JournalKind.Reward]: { label: 'Odměna', icon: 'award', tone: income },
  [JournalKind.StakingReward]: { label: 'Odměna ze stakingu', icon: 'stack-2', tone: income },
  [JournalKind.Fee]: { label: 'Poplatek', icon: 'receipt-tax', tone: 'kind-fee' },
  [JournalKind.Transfer]: { label: 'Přesun', icon: 'arrows-exchange', tone: neutral },
  [JournalKind.Exchange]: { label: 'Výměna', icon: 'replace', tone: neutral },
  [JournalKind.CurrencyExchange]: { label: 'Směna měny', icon: 'exchange', tone: neutral },
  [JournalKind.StockSplit]: { label: 'Rozdělení akcií', icon: 'arrows-split-2', tone: neutral },
  [JournalKind.SpinOff]: { label: 'Spin-off', icon: 'arrows-split-2', tone: neutral },
  [JournalKind.Merger]: { label: 'Fúze', icon: 'replace', tone: neutral },
  [JournalKind.Vesting]: { label: 'Přidělení akcií', icon: 'briefcase', tone: 'kind-vesting' },
};

export const groupLooks: Record<JournalGroup, JournalLook> = {
  [JournalGroup.Buys]: { ...buy, label: 'Nákupy' },
  [JournalGroup.Sells]: { ...sell, label: 'Prodeje' },
  [JournalGroup.Deposits]: { ...deposit, label: 'Vklady' },
  [JournalGroup.Withdrawals]: { ...withdrawal, label: 'Výběry' },
  [JournalGroup.Income]: { label: 'Příjmy a odměny', icon: 'gift', tone: income },
  [JournalGroup.Fees]: { label: 'Poplatky a daně', icon: 'receipt-tax', tone: 'kind-fee' },
  [JournalGroup.Transfers]: { label: 'Přesuny', icon: 'arrows-exchange', tone: neutral },
  [JournalGroup.Other]: { label: 'Ostatní', icon: 'dots', tone: neutral },
};

/** The chips of the groups with their counts, in the order of the groups. */
export function groupChips(counts: readonly { group: JournalGroup; count: number }[]): ChipOption<JournalGroup>[] {
  const byGroup = new Map(counts.map((item) => [item.group, item.count]));
  return Object.values(JournalGroup).map((group) => ({
    value: group,
    ...groupLooks[group],
    count: byGroup.get(group) ?? 0,
  }));
}

/** Cash shows no link of its own; its symbol is the currency. */
export const isCash = (kind: AssetKind) => kind === AssetKind.Currency;
