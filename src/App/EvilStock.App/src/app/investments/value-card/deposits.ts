import type { PortfolioNames } from '../names';
import type { InvestmentInflowItem, InvestmentOutflowItem } from '../../api/generated/model';

/** A transfer into the selection from one portfolio within a month. */
export interface MonthTransfer {
  label: string;
  amount: number;
}

/** What came into and left the selection in the days of one month within the period. */
export interface DepositMonth {
  from: string;
  to: string;
  /** The period holds only a part of the month. */
  partial: boolean;
  /** Deposits and transfers into the selection. */
  deposits: number;
  transfers: MonthTransfer[];
  /** Withdrawals and transfers out of the selection. */
  withdrawals: number;
}

export interface MonthlyDeposits {
  months: DepositMonth[];
  deposits: number;
  withdrawals: number;
  /** The deposits per month of the period's length, a part of a month counted by its days. */
  average: number;
}

function day(year: number, month: number, date: number): string {
  return new Date(Date.UTC(year, month, date)).toISOString().slice(0, 10);
}

function daysBetween(from: string, to: string): number {
  return (Date.parse(to) - Date.parse(from)) / 86_400_000 + 1;
}

/** The months of the period from `from` to `to` with what came into and left the selection in each. */
export function monthlyDeposits(
  from: string,
  to: string,
  inflows: readonly InvestmentInflowItem[],
  outflows: readonly InvestmentOutflowItem[],
  names: PortfolioNames,
): MonthlyDeposits {
  const months: DepositMonth[] = [];
  let length = 0;
  const [year = 0, firstMonth = 1] = from.split('-').map(Number);
  let month = firstMonth - 1;
  for (let first = from; first <= to;) {
    const last = day(year, month + 1, 0);
    const monthFrom = first;
    const monthTo = last < to ? last : to;
    const days = daysBetween(day(year, month, 1), last);
    const held = daysBetween(monthFrom, monthTo);
    length += held / days;
    months.push({ from: monthFrom, to: monthTo, partial: held < days, deposits: 0, transfers: [], withdrawals: 0 });
    month += 1;
    first = day(year, month, 1);
  }
  const monthOf = (itemDay: string) => months.find((candidate) => itemDay >= candidate.from && itemDay <= candidate.to);
  for (const inflow of inflows) {
    const target = monthOf(inflow.day);
    if (!target) continue;
    target.deposits += inflow.amount;
    if (!inflow.sourcePortfolioId) continue;
    const source =
      names.ofId(inflow.sourcePortfolioId)?.short ?? `${inflow.sourceAccount ?? ''} · ${inflow.sourcePortfolio ?? ''}`;
    const label = `Převod z ${source}`;
    const transfer = target.transfers.find((known) => known.label === label);
    if (transfer) transfer.amount += inflow.amount;
    else target.transfers.push({ label, amount: inflow.amount });
  }
  for (const outflow of outflows) {
    const target = monthOf(outflow.day);
    if (target) target.withdrawals += outflow.amount;
  }
  const deposits = months.reduce((sum, item) => sum + item.deposits, 0);
  const withdrawals = months.reduce((sum, item) => sum + item.withdrawals, 0);
  return { months, deposits, withdrawals, average: length > 0 ? deposits / length : 0 };
}
