import type { AccountItem } from '../../api/generated/model';
import { Platform } from '../../api/generated/model';
import { CheckTreeNode } from '../../ui/check-tree/check-tree';

export const platformNames: Record<Platform, string> = {
  [Platform.Portu]: 'Portu',
  [Platform.Trading212]: 'Trading 212',
  [Platform.Revolut]: 'Revolut',
  [Platform.Trezor]: 'Trezor',
  [Platform.Ibi]: 'IBI',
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
      : [{ id: `platform:${platform}`, label: platformNames[platform], icon: 'building-bank' as const, children }];
  });
}
