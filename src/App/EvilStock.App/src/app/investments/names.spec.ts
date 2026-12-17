import type { AccountItem } from '../api/generated/model';
import { type CheckTreeNode, filterNodes } from '../ui/check-tree/check-tree';
import { PortfolioNames } from './names';
import { selectionTree } from './selection-tree';

const classic: AccountItem = {
  id: 'classic',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [
    { id: 'shares', name: 'Akciové' },
    { id: 'bonds', name: 'Dluhopisové' },
  ],
};
const dip: AccountItem = {
  id: 'dip',
  platform: 'Portu',
  name: 'DIP',
  portfolios: [{ id: 'pension', name: 'Penzijní' }],
};
const crypto: AccountItem = {
  id: 'crypto',
  platform: 'Revolut',
  name: 'Krypto',
  portfolios: [
    { id: 'btc', name: 'BTC', coinName: 'Bitcoin' },
    { id: 'eth', name: 'ETH' },
    { id: 'zzz', name: 'ZZZ', coinName: 'Alpha Coin' },
  ],
};
const invest: AccountItem = {
  id: 'invest',
  platform: 'Trading212',
  name: 'Invest',
  portfolios: [{ id: 'pie', name: 'Mimo Pies' }],
};

describe('PortfolioNames', () => {
  const names = new PortfolioNames([classic, dip, crypto, invest]);

  it('names the account beside another of its platform', () => {
    expect(names.ofId('bonds')).toEqual({
      name: 'Dluhopisové',
      where: 'Portu · Klasický',
      context: 'Klasický',
      short: 'Klasický · Dluhopisové',
    });
  });

  it('shows an account with one portfolio under the account name', () => {
    expect(names.ofId('pension')).toEqual({ name: 'DIP', where: 'Portu', context: 'Portu', short: 'Portu · DIP' });
  });

  it('leaves out the only account of a platform', () => {
    expect(names.ofId('eth')).toEqual({ name: 'ETH', where: 'Revolut', context: 'Revolut', short: 'Revolut · ETH' });
    expect(names.account('Revolut', 'Krypto')).toBe('Revolut');
    expect(names.hidesAccountOf('crypto')).toBe(true);
    expect(names.hidesAccountOf('classic')).toBe(false);
  });

  it('puts the name of a coin before its symbol', () => {
    expect(names.ofId('btc')).toEqual({
      name: 'Bitcoin (BTC)',
      where: 'Revolut',
      context: 'Revolut',
      short: 'Revolut · Bitcoin (BTC)',
    });
    expect(names.label('Portu', 'DIP', 'Penzijní')).toBe('Penzijní');
  });

  it('counts an account without a portfolio', () => {
    const empty: AccountItem = { id: 'empty', platform: 'Revolut', name: 'Prázdný', portfolios: [] };
    expect(new PortfolioNames([crypto, empty]).account('Revolut', 'Krypto')).toBe('Revolut · Krypto');
  });
});

describe('selectionTree', () => {
  const tree = selectionTree([classic, dip, crypto, invest]);

  it('joins an account with its only portfolio and leaves out the only account of a platform', () => {
    const labels = (nodes: readonly CheckTreeNode[] = tree): unknown[] =>
      nodes.map((node) => (node.children ? [node.label, labels(node.children)] : node.label));
    expect(labels()).toEqual([
      ['Portu', [['Klasický', ['Akciové', 'Dluhopisové']], 'DIP']],
      ['Trading 212', ['Invest']],
      ['Revolut', ['Alpha Coin (ZZZ)', 'Bitcoin (BTC)', 'ETH']],
    ]);
  });

  it('finds a portfolio by the name it does not show', () => {
    expect(filterNodes(tree, 'penzij').map((node) => node.label)).toEqual(['Portu']);
    expect(filterNodes(tree, 'krypto').map((node) => node.label)).toEqual(['Revolut']);
  });
});
