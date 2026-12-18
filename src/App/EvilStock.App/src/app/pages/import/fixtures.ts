import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type {
  AccountItem,
  AnyCoinImportItem,
  DataSource,
  ImportRunItem,
  ImportRunPageItem,
  PortuImportItem,
  PriceDownloadStateItem,
  RevolutImportItem,
  Trading212DownloadStateItem,
  TrezorImportItem,
  WalletDownloadStateItem,
} from '../../api/generated/model';

// Synthetic data and helpers of the import specs.

export const classic: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [],
};

export const crypto: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000003',
  platform: 'Revolut',
  name: 'Krypto',
  portfolios: [],
};

export const revolutImported: RevolutImportItem = {
  importRunId: '0193a000-0000-7000-8000-000000000012',
  outcome: 'Succeeded',
  newRows: 140,
  knownRows: 20,
  newAssets: ['BTC', 'XYZ'],
  newAssetsWithoutPriceSource: ['XYZ'],
  warnings: [],
};

export const wallet: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000004',
  platform: 'Trezor',
  name: 'Peněženka',
  portfolios: [],
};

export const trezorImported: TrezorImportItem = {
  importRunId: '0193a000-0000-7000-8000-000000000013',
  outcome: 'Succeeded',
  newTransactions: 40,
  knownTransactions: 0,
  newPortfolios: ['BTC', 'ETH'],
  newAssets: [],
  pairedTransfers: 2,
  unpairedTransfers: Array.from({ length: 7 }, (_, index) => ({
    day: `2025-08-${String(10 + index)}`,
    portfolio: 'BTC',
    kind: 'TransferIn' as const,
    symbol: 'BTC',
    counterparty: null,
  })),
  skippedTokens: ['ABC', 'DEF'],
  warnings: [],
};

export const anyCoinImported: AnyCoinImportItem = {
  importRunId: '0193a000-0000-7000-8000-000000000014',
  outcome: 'Succeeded',
  newPurchases: 12,
  knownPurchases: 3,
  pairedPurchases: 11,
  waitingPurchases: [{ day: '2026-12-09', symbol: 'ETH' }],
  warnings: [],
};

export const state: PriceDownloadStateItem = {
  sources: [
    { source: 'Cnb', assetCount: 2, benchmarkCount: 1, lastRun: null },
    { source: 'Csu', assetCount: 0, benchmarkCount: 1, lastRun: null },
    { source: 'Yahoo', assetCount: 14, benchmarkCount: 5, lastRun: null },
  ],
  intervalMinutes: 60,
  nextDownload: null,
  pending: false,
};

export const run: ImportRunItem = {
  id: '0193a000-0000-7000-8000-000000000010',
  source: 'Portu',
  accountId: classic.id,
  accountName: 'Klasický',
  started: '2026-12-08T21:04:00Z',
  finished: '2026-12-08T21:04:02Z',
  outcome: 'Failed',
  newRows: 0,
  error: 'Řádek 214: Neznámý typ transakce.',
  warnings: [],
  deletable: false,
};

export const imported: PortuImportItem = {
  importRunId: '0193a000-0000-7000-8000-000000000011',
  outcome: 'Succeeded',
  newTransactions: 312,
  knownTransactions: 1204,
  newPortfolios: ['Vlastní ETF'],
  newAssets: ['XYZW', 'ABCD'],
  newAssetsWithoutPriceSource: ['XYZW'],
  pairedTransfers: 3,
  unpairedTransfers: [
    { day: '2025-03-14', portfolio: 'Akciové', kind: 'TransferOut', symbol: 'CZK', counterparty: 'DIP' },
  ],
  warnings: [],
};

export const trading212Off: Trading212DownloadStateItem = {
  configured: false,
  lastRun: null,
  nextDownload: null,
  running: false,
};

export const trading212Run: ImportRunItem = {
  id: '0193a000-0000-7000-8000-000000000020',
  source: 'Trading212',
  accountId: '0193a000-0000-7000-8000-000000000002',
  accountName: 'Invest',
  started: '2026-12-09T10:00:00Z',
  finished: '2026-12-09T10:00:40Z',
  outcome: 'SucceededWithWarnings',
  newRows: 12,
  error: null,
  warnings: ['AAA_US_EQ 2026-12-08: Pie nejde určit, obchod je mimo Pies'],
  deletable: false,
};

export const trading212On: Trading212DownloadStateItem = {
  configured: true,
  lastRun: trading212Run,
  nextDownload: '2026-12-09T11:00:00Z',
  running: false,
};

export const walletNone: WalletDownloadStateItem = {
  addresses: 0,
  networks: 0,
  lastRun: null,
  nextDownload: null,
  running: false,
};

export const walletRun: ImportRunItem = {
  id: '0193a000-0000-7000-8000-000000000030',
  source: 'Blockchain',
  accountId: '0193a000-0000-7000-8000-000000000004',
  accountName: 'Hlavní',
  started: '2026-12-09T10:00:00Z',
  finished: '2026-12-09T10:00:40Z',
  outcome: 'SucceededWithWarnings',
  newRows: 1,
  error: null,
  warnings: ['Solana: nepodařilo se přečíst, příští stažení to zkusí znovu', 'XRP: v evidenci 1, na blockchainu 2'],
  deletable: false,
};

/** Answers the one request of the method and URL, waiting for it. */
export async function respond(method: string, url: string, body: unknown, status = 200) {
  const request = await waitFor(() => TestBed.inject(HttpTestingController).expectOne({ method, url }));
  request.flush(body as object, { status, statusText: String(status) });
  return request;
}

/** Answers every request of the URL made so far, waiting for the first. */
export async function respondAll(url: string, body: unknown) {
  const controller = TestBed.inject(HttpTestingController);
  const requests = await waitFor(() => {
    const found = controller.match({ method: 'GET', url });
    if (found.length === 0) throw new Error(`No request of ${url} was made.`);
    return found;
  });
  for (const request of requests) request.flush(body as object);
}

export async function chooseFile(file = new File(['Datum;Portfolio'], 'portu.csv', { type: 'text/csv' })) {
  await userEvent.setup().upload(screen.getByLabelText(/Vybrat soubor/), file);
}

/** The address of a page of the runs of the sources. */
export function runsUrl(sources: readonly DataSource[], hideUnchanged = false, page = 1, pageSize = 20): string {
  const source = sources.map((name) => `source=${name}`).join('&');
  return `/api/import-runs?${source}&hideUnchanged=${String(hideUnchanged)}&page=${String(page)}&pageSize=${String(pageSize)}`;
}

/** A page of runs; all of them unless `total` says more. */
export function runsPage(items: ImportRunItem[], unchanged = 0, total = items.length): ImportRunPageItem {
  return { items, total, unchanged };
}
