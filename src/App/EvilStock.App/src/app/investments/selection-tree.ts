import type { AccountItem } from '../api/generated/model';
import { Platform } from '../api/generated/model';
import { CheckTreeNode } from '../ui/check-tree/check-tree';
import { IconName } from '../ui/icon/icons';

/** The import page of a platform's data. */
export const sourceLinks: Record<Platform, string> = {
  [Platform.Portu]: '/import/portu',
  [Platform.Trading212]: '/import/trading-212',
  [Platform.Revolut]: '/import/revolut',
  [Platform.Trezor]: '/import/trezor',
  [Platform.EmployeeShares]: '/import/employee-shares',
};

export const platformNames: Record<Platform, string> = {
  [Platform.Portu]: 'Portu',
  [Platform.Trading212]: 'Trading 212',
  [Platform.Revolut]: 'Revolut',
  [Platform.Trezor]: 'Trezor',
  [Platform.EmployeeShares]: 'Zaměstnanecké akcie',
};

export const platformIcons: Record<Platform, IconName> = {
  [Platform.Portu]: 'building-bank',
  [Platform.Trading212]: 'chart-candle',
  [Platform.Revolut]: 'credit-card',
  [Platform.Trezor]: 'shield-lock',
  [Platform.EmployeeShares]: 'briefcase',
};

/** Platforms, their accounts and the accounts' portfolios; an account without a portfolio has nothing to check. */
export function selectionTree(accounts: readonly AccountItem[]): CheckTreeNode[] {
  return Object.values(Platform).flatMap((platform) => {
    const children = accounts
      .filter((account) => account.platform === platform && account.portfolios.length > 0)
      .map((account) => ({
        id: `account:${account.id}`,
        label: account.name,
        icon: 'wallet' as const,
        children: account.portfolios.map((portfolio) => ({
          id: portfolio.id,
          label: portfolio.name,
          icon: 'folder' as const,
        })),
      }));
    return children.length === 0
      ? []
      : [{ id: `platform:${platform}`, label: platformNames[platform], icon: platformIcons[platform], children }];
  });
}
