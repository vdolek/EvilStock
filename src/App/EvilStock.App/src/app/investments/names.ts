import { Injectable, computed } from '@angular/core';
import { listAccountsResource } from '../api/generated';
import type { AccountItem } from '../api/generated/model';
import { Platform } from '../api/generated/model';

export const platformNames: Record<Platform, string> = {
  [Platform.Portu]: 'Portu',
  [Platform.Trading212]: 'Trading 212',
  [Platform.Revolut]: 'Revolut',
  [Platform.Trezor]: 'Trezor',
  [Platform.EmployeeShares]: 'Zaměstnanecké akcie',
};

/** How a portfolio is shown: its name and, under it, where it lives. */
export interface PortfolioName {
  readonly name: string;
  readonly where: string;
  /** The account, or the platform where the account is not shown. */
  readonly context: string;
  /** The context and the name. */
  readonly short: string;
}

/**
 * The names of portfolios and accounts as shown: a platform with one account does not name the account, and an account
 * with one portfolio stands for it under the account's name.
 */
export class PortfolioNames {
  private readonly accountCounts = new Map<Platform, number>();
  private readonly portfolioCounts = new Map<string, number>();
  private readonly accountPlatforms = new Map<string, Platform>();
  private readonly byId = new Map<string, { platform: Platform; account: string; portfolio: string }>();
  private readonly coinNames = new Map<string, string>();

  constructor(accounts: readonly AccountItem[]) {
    for (const account of accounts) {
      this.accountCounts.set(account.platform, (this.accountCounts.get(account.platform) ?? 0) + 1);
      this.accountPlatforms.set(account.id, account.platform);
      this.portfolioCounts.set(key(account.platform, account.name), account.portfolios.length);
      for (const portfolio of account.portfolios) {
        this.byId.set(portfolio.id, { platform: account.platform, account: account.name, portfolio: portfolio.name });
        if (portfolio.coinName)
          this.coinNames.set(key(account.platform, account.name, portfolio.name), portfolio.coinName);
      }
    }
  }

  /** Whether the platform's only account goes unnamed. */
  hidesAccount(platform: Platform): boolean {
    return this.accountCounts.get(platform) === 1;
  }

  /** Whether the account of the id goes unnamed; an unknown account is named. */
  hidesAccountOf(accountId: string): boolean {
    const platform = this.accountPlatforms.get(accountId);
    return platform !== undefined && this.hidesAccount(platform);
  }

  /** Whether the account and its only portfolio are shown as one. */
  joinsPortfolio(platform: Platform, account: string): boolean {
    return this.portfolioCounts.get(key(platform, account)) === 1;
  }

  /** The platform and the account, or the platform alone where the account goes unnamed. */
  account(platform: Platform, account: string): string {
    return this.hidesAccount(platform) ? platformNames[platform] : `${platformNames[platform]} · ${account}`;
  }

  /** The portfolio's own name; a coin portfolio's with the coin's name before the symbol. */
  label(platform: Platform, account: string, portfolio: string): string {
    const coin = this.coinNames.get(key(platform, account, portfolio));
    return coin ? `${coin} (${portfolio})` : portfolio;
  }

  portfolio(platform: Platform, account: string, portfolio: string): PortfolioName {
    const joined = this.joinsPortfolio(platform, account);
    const name = joined ? account : this.label(platform, account, portfolio);
    const context = joined || this.hidesAccount(platform) ? platformNames[platform] : account;
    const where = joined ? platformNames[platform] : this.account(platform, account);
    return { name, where, context, short: `${context} · ${name}` };
  }

  /** The portfolio of the id, none for an id of no known portfolio. */
  ofId(id: string): PortfolioName | undefined {
    const known = this.byId.get(id);
    return known && this.portfolio(known.platform, known.account, known.portfolio);
  }
}

function key(platform: Platform, account: string, portfolio?: string): string {
  return portfolio === undefined ? `${platform}:${account}` : `${platform}:${account}:${portfolio}`;
}

/** The names as shown, from the accounts the server lists; `reload` follows a change of the accounts. */
@Injectable()
export class ShownNames {
  private readonly accounts = listAccountsResource();
  readonly value = computed(() => new PortfolioNames(this.accounts.hasValue() ? this.accounts.value() : []));

  reload(): void {
    this.accounts.reload();
  }
}
