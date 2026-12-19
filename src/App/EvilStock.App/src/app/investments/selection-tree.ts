import type { AccountItem } from '../api/generated/model';
import { Platform } from '../api/generated/model';
import { CheckTreeNode } from '../ui/check-tree/check-tree';
import { IconName } from '../ui/icon/icons';
import { PortfolioNames, platformNames } from './names';

/** The import page of a platform's data. */
export const sourceLinks: Record<Platform, string> = {
  [Platform.Portu]: '/import/portu',
  [Platform.Trading212]: '/import/trading-212',
  [Platform.Revolut]: '/import/revolut',
  [Platform.Trezor]: '/import/trezor',
  [Platform.EmployeeShares]: '/import/employee-shares',
};

export const platformIcons: Record<Platform, IconName> = {
  [Platform.Portu]: 'building-bank',
  [Platform.Trading212]: 'chart-infographic',
  [Platform.Revolut]: 'credit-card',
  [Platform.Trezor]: 'shield-lock',
  [Platform.EmployeeShares]: 'briefcase',
};

/**
 * Platforms, their accounts and the accounts' portfolios; an account without a portfolio has nothing to check. A
 * platform's only account and an account's only portfolio are left out as `PortfolioNames` says; search still finds
 * them by name.
 */
export function selectionTree(accounts: readonly AccountItem[]): CheckTreeNode[] {
  const names = new PortfolioNames(accounts);
  return Object.values(Platform).flatMap((platform) => {
    const held = accounts.filter((account) => account.platform === platform && account.portfolios.length > 0);
    const hideAccount = names.hidesAccount(platform);
    const children = held.flatMap((account): CheckTreeNode[] => {
      const [only] = account.portfolios;
      if (account.portfolios.length === 1)
        return [
          { id: only.id, label: account.name, icon: 'folder', also: names.label(platform, account.name, only.name) },
        ];
      const portfolios = account.portfolios
        .map((portfolio): CheckTreeNode => ({
          id: portfolio.id,
          label: names.label(platform, account.name, portfolio.name),
          icon: 'folder',
          ...(hideAccount ? { also: account.name } : {}),
        }))
        .sort((a, b) => a.label.localeCompare(b.label, 'cs'));
      return hideAccount
        ? portfolios
        : [{ id: `account:${account.id}`, label: account.name, icon: 'wallet', children: portfolios }];
    });
    return children.length === 0
      ? []
      : [{ id: `platform:${platform}`, label: platformNames[platform], icon: platformIcons[platform], children }];
  });
}
