import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type {
  AccountItem,
  AnyCoinImportItem,
  ImportRunItem,
  PortuImportItem,
  PriceDownloadItem,
  PriceDownloadStateItem,
  RevolutImportItem,
  Trading212DownloadStateItem,
  TrezorImportItem,
  WalletDownloadStateItem,
} from '../../api/generated/model';
import { Data } from './data';

const classic: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [],
};

const crypto: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000003',
  platform: 'Revolut',
  name: 'Krypto',
  portfolios: [],
};

const revolutImported: RevolutImportItem = {
  importRunId: '0193a000-0000-7000-8000-000000000012',
  outcome: 'Succeeded',
  newRows: 140,
  knownRows: 20,
  newAssets: ['BTC', 'XYZ'],
  newAssetsWithoutPriceSource: ['XYZ'],
  warnings: [],
};

const wallet: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000004',
  platform: 'Trezor',
  name: 'Peněženka',
  portfolios: [],
};

const trezorImported: TrezorImportItem = {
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

const anyCoinImported: AnyCoinImportItem = {
  importRunId: '0193a000-0000-7000-8000-000000000014',
  outcome: 'Succeeded',
  newPurchases: 12,
  knownPurchases: 3,
  pairedPurchases: 11,
  waitingPurchases: [{ day: '2026-12-09', symbol: 'ETH' }],
  warnings: [],
};

const state: PriceDownloadStateItem = {
  sources: [
    { source: 'Cnb', assetCount: 2, lastRun: null },
    { source: 'Yahoo', assetCount: 14, lastRun: null },
  ],
  intervalMinutes: 60,
  nextDownload: null,
  pending: false,
};

const run: ImportRunItem = {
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

const imported: PortuImportItem = {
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

const trading212Off: Trading212DownloadStateItem = {
  configured: false,
  lastRun: null,
  nextDownload: null,
  running: false,
};

const trading212Run: ImportRunItem = {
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

const trading212On: Trading212DownloadStateItem = {
  configured: true,
  lastRun: trading212Run,
  nextDownload: '2026-12-09T11:00:00Z',
  running: false,
};

const walletNone: WalletDownloadStateItem = {
  addresses: 0,
  networks: 0,
  lastRun: null,
  nextDownload: null,
  running: false,
};

const walletRun: ImportRunItem = {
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

let http: HttpTestingController | undefined;

async function respond(method: string, url: string, body: unknown, status = 200) {
  const controller = http ?? TestBed.inject(HttpTestingController);
  const request = await waitFor(() => controller.expectOne({ method, url }));
  request.flush(body as object, { status, statusText: String(status) });
  return request;
}

async function setup(
  accounts: AccountItem[] = [classic],
  runs: ImportRunItem[] = [],
  trading212: Trading212DownloadStateItem = trading212Off,
  wallet: WalletDownloadStateItem = walletNone,
) {
  await render(Data, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  http = TestBed.inject(HttpTestingController);
  // The upload and the employee shares each list the accounts.
  const controller = http;
  const lists = await waitFor(() => {
    const requests = controller.match({ method: 'GET', url: '/api/accounts' });
    if (requests.length === 0) throw new Error('No account list was requested.');
    return requests;
  });
  for (const list of lists) list.flush(accounts);
  if (lists.length === 1) await respond('GET', '/api/accounts', accounts);
  await respond('GET', '/api/trading212-downloads', trading212);
  await respond('GET', '/api/wallet-downloads', wallet);
  await respond('GET', '/api/price-downloads', state);
  await respond('GET', '/api/import-runs', runs);
}

async function chooseFile(file = new File(['Datum;Portfolio'], 'portu.csv', { type: 'text/csv' })) {
  await userEvent.setup().upload(screen.getByLabelText(/Vybrat soubor/), file);
}

/** The account select of the upload card. */
function uploadAccount() {
  return within(screen.getByRole('region', { name: 'Nahrát soubor' })).getByRole<HTMLSelectElement>('combobox', {
    name: /Účet/,
  });
}

describe('Data', () => {
  afterEach(() => {
    http?.verify();
    http = undefined;
  });

  it('renders', async () => {
    await setup();

    expect(screen.getByRole('heading', { level: 1, name: 'Data' })).toBeTruthy();
    expect(await screen.findByText('Zatím neproběhlo žádné nahrání ani stažení.')).toBeTruthy();
  });

  it('lists a refused upload as Odmítnuto with its reason', async () => {
    await setup([classic], [run]);

    const row = within(await screen.findByRole('table', { name: 'Poslední běhy' })).getByRole('row', {
      name: /Portu · Klasický/,
    });
    expect(within(row).getByText('Odmítnuto')).toBeTruthy();
    expect(within(row).getByText('Řádek 214: Neznámý typ transakce.')).toBeTruthy();
  });

  it('lists a failed wallet download as Selhalo with its reason', async () => {
    const failed: ImportRunItem = {
      ...walletRun,
      outcome: 'Failed',
      newRows: 0,
      error: 'Žádnou síť se nepodařilo přečíst.',
      warnings: [],
    };
    await setup([classic], [failed]);

    const row = within(await screen.findByRole('table', { name: 'Poslední běhy' })).getByRole('row', {
      name: /Blockchain · Hlavní/,
    });
    expect(within(row).getByText('Selhalo')).toBeTruthy();
    expect(within(row).getByText('Žádnou síť se nepodařilo přečíst.')).toBeTruthy();
  });

  it('deletes the latest upload of an account after a confirmation and shows it as Smazáno', async () => {
    const latest: ImportRunItem = { ...run, outcome: 'Succeeded', newRows: 12, error: null, deletable: true };
    await setup([classic], [latest]);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: /^Smazat import/ }));
    await user.click(screen.getByRole('button', { name: 'Smazat' }));
    await respond('DELETE', `/api/import-runs/${latest.id}`, null, 204);
    await respond('GET', '/api/import-runs', [{ ...latest, deleted: '2026-12-09T19:50:00Z', deletable: false }]);
    await respond('GET', '/api/price-downloads', state);

    expect(await screen.findByText('Smazáno')).toBeTruthy();
    expect(screen.queryByRole('button', { name: /^Smazat import/ })).toBeNull();
  });

  it('uploads the file to the chosen account, shows the result and reloads the runs', async () => {
    await setup();
    await chooseFile();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Nahrát' }));
    const upload = await respond('POST', `/api/accounts/${classic.id}/portu-imports`, imported, 201);
    await respond('GET', '/api/import-runs', []);
    await respond('GET', '/api/price-downloads', state);
    // A download that ended before the state loaded reloads the runs too.
    await respond('GET', '/api/import-runs', []);

    expect((upload.request.body as FormData).get('file')).toBeInstanceOf(File);
    const result = await screen.findByRole('region', { name: 'Výsledek nahrání' });
    expect(within(result).getByText(/Data účtu Portu · Klasický jsou k/)).toBeTruthy();
    expect(within(result).getByText('3 přesuny spárovány', { exact: false })).toBeTruthy();
    expect(within(result).getByText('14. 3. 2025: převod CZK z Akciové do DIP')).toBeTruthy();
    expect(within(result).getByText(/Fond XYZW nemá zdroj ceny/)).toBeTruthy();
  });

  it('follows the download an upload started and reloads the runs once it ends', async () => {
    await setup();
    await chooseFile();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond('POST', `/api/accounts/${classic.id}/portu-imports`, imported, 201);
    await respond('GET', '/api/import-runs', []);
    await respond('GET', '/api/price-downloads', { ...state, pending: true });

    expect(await screen.findByText(/Stahuji ceny nově nahraných transakcí/)).toBeTruthy();

    const controller = TestBed.inject(HttpTestingController);
    const poll = await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/price-downloads' }), {
      timeout: 4000,
    });
    poll.flush(state);
    await respond('GET', '/api/import-runs', []);

    await waitFor(() => {
      expect(screen.queryByText(/Stahuji ceny nově nahraných transakcí/)).toBeNull();
    });
  }, 10_000);

  it('uploads a Revolut statement to the chosen Revolut account and shows its rows', async () => {
    await setup([classic, crypto]);
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Výpis Revolut' }));
    await waitFor(() => {
      expect(uploadAccount().value).toBe(crypto.id);
    });
    expect(screen.queryByRole('option', { name: /Portu/ })).toBeNull();
    await chooseFile(new File(['Symbol,Type'], 'revolut.csv', { type: 'text/csv' }));
    await user.click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond('POST', `/api/accounts/${crypto.id}/revolut-imports`, revolutImported, 201);
    await respond('GET', '/api/import-runs', []);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', '/api/import-runs', []);

    const result = await screen.findByRole('region', { name: 'Výsledek nahrání' });
    expect(within(result).getByText(/Data účtu Revolut · Krypto jsou k/)).toBeTruthy();
    expect(within(result).getByText('Nové řádky')).toBeTruthy();
    expect(within(result).getByText(/Mince XYZ nemá zdroj ceny/)).toBeTruthy();
  });

  it('uploads several Trezor Suite exports at once and lists the first unpaired transfers', async () => {
    await setup([classic, wallet]);
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Trezor Suite' }));
    await waitFor(() => {
      expect(uploadAccount().value).toBe(wallet.id);
    });
    await user.upload(screen.getByLabelText(/Vybrat soubory/), [
      new File(['Timestamp'], 'bitcoin.csv', { lastModified: 1 }),
      new File(['Timestamp'], 'ethereum.csv', { type: 'text/csv' }),
    ]);
    await user.upload(
      screen.getByLabelText(/Vybrat soubory/),
      new File(['Timestamp'], 'bitcoin.csv', { lastModified: 1 }),
    );
    await user.click(screen.getByRole('button', { name: 'Odebrat soubor ethereum.csv' }));
    await user.upload(screen.getByLabelText(/Vybrat soubory/), new File(['Timestamp'], 'solana.csv'));
    await user.click(screen.getByRole('button', { name: 'Nahrát' }));
    const upload = await respond('POST', `/api/accounts/${wallet.id}/trezor-imports`, trezorImported, 201);
    await respond('GET', '/api/import-runs', []);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', '/api/import-runs', []);

    const sent = (upload.request.body as FormData).getAll('files').map((file) => (file as File).name);
    expect(sent).toEqual(['bitcoin.csv', 'solana.csv']);
    const result = await screen.findByRole('region', { name: 'Výsledek nahrání' });
    expect(within(result).getByText('Soubory uloženy.')).toBeTruthy();
    expect(within(result).getByText(/Data účtu Trezor · Peněženka jsou k/)).toBeTruthy();
    expect(within(result).getAllByText(/: příchod BTC do BTC/)).toHaveLength(5);
    expect(within(result).getByText('a další 2')).toBeTruthy();
    expect(within(result).getByText('Tokeny ABC a DEF nemají zdroj ceny a neuložily se.')).toBeTruthy();
  });

  it('refuses more Trezor Suite exports than one upload takes until one is removed', async () => {
    await setup([wallet]);
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Trezor Suite' }));
    const files = Array.from({ length: 19 }, (_, index) => new File(['Timestamp'], `ucet-${String(index)}.csv`));
    await user.upload(screen.getByLabelText(/Vybrat soubory/), files);
    await user.upload(screen.getByLabelText(/Vybrat soubory/), [
      new File(['Timestamp'], 'ucet-19.csv'),
      new File(['Timestamp'], 'ucet-20.csv'),
    ]);

    expect(await screen.findByText('Najednou jde nahrát nejvýš 20 souborů.')).toBeTruthy();
    expect(within(screen.getByRole('list', { name: 'Vybrané soubory' })).getAllByRole('listitem')).toHaveLength(19);

    await user.click(screen.getByRole('button', { name: 'Odebrat soubor ucet-0.csv' }));
    expect(screen.queryByText('Najednou jde nahrát nejvýš 20 souborů.')).toBeNull();
  });

  it('uploads an AnyCoin export to the Trezor account and lists the purchases still waiting', async () => {
    await setup([wallet]);
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Trezor Suite' }));
    await user.click(screen.getByRole('button', { name: 'AnyCoin' }));
    await waitFor(() => {
      expect(uploadAccount().value).toBe(wallet.id);
    });
    await chooseFile(new File(['UID,DATE'], 'anycoin.csv', { type: 'text/csv' }));
    await user.click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond('POST', `/api/accounts/${wallet.id}/anycoin-imports`, anyCoinImported, 201);
    await respond('GET', '/api/import-runs', []);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', '/api/import-runs', []);

    const result = await screen.findByRole('region', { name: 'Výsledek nahrání' });
    expect(within(result).getByText(/k účtu Trezor · Peněženka/)).toBeTruthy();
    expect(within(result).queryByText(/Data účtu/)).toBeNull();
    expect(within(result).getByText(/1 nákup čeká na příchod do peněženky/)).toBeTruthy();
    expect(within(result).getByText('9. 12. 2026: ETH')).toBeTruthy();
  });

  it('clears the result and the chosen account when the source changes', async () => {
    await setup([classic, crypto]);
    const user = userEvent.setup();
    await chooseFile();
    await user.click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond('POST', `/api/accounts/${classic.id}/portu-imports`, imported, 201);
    await respond('GET', '/api/import-runs', []);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', '/api/import-runs', []);
    await screen.findByRole('region', { name: 'Výsledek nahrání' });

    await user.click(screen.getByRole('button', { name: 'Výpis Revolut' }));

    expect(screen.queryByRole('region', { name: 'Výsledek nahrání' })).toBeNull();
    await waitFor(() => {
      expect(uploadAccount().value).toBe(crypto.id);
    });
  });

  it('lists a refused Revolut upload as Odmítnuto with its reason', async () => {
    await setup([crypto], [{ ...run, source: 'Revolut', accountId: crypto.id, accountName: 'Krypto' }]);

    const row = within(await screen.findByRole('table', { name: 'Poslední běhy' })).getByRole('row', {
      name: /Revolut · Krypto/,
    });
    expect(within(row).getByText('Odmítnuto')).toBeTruthy();
    expect(within(row).getByText('Řádek 214: Neznámý typ transakce.')).toBeTruthy();
  });

  it('shows the reason of a refused file', async () => {
    await setup();
    await chooseFile();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond(
      'POST',
      `/api/accounts/${classic.id}/portu-imports`,
      { errors: { file: ['Řádek 3: Neznámý typ transakce.'] } },
      400,
    );
    await respond('GET', '/api/import-runs', [run]);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', '/api/import-runs', [run]);

    expect((await screen.findByRole('alert')).textContent).toContain('Řádek 3: Neznámý typ transakce.');
  });

  it('refuses a file over 5 MB before sending it', async () => {
    await setup();
    const large = new File(['x'], 'velky.csv', { type: 'text/csv' });
    Object.defineProperty(large, 'size', { value: 5 * 1024 * 1024 + 1 });

    await chooseFile(large);
    await userEvent.setup().click(screen.getByRole('button', { name: 'Nahrát' }));

    expect(await screen.findByText(/je větší než 5 MB/)).toBeTruthy();
  });

  it('creates an account and chooses it', async () => {
    await setup([]);
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Nový účet' }));
    await user.type(screen.getByLabelText(/^Název nového účtu/), 'DIP');
    await user.click(screen.getByRole('button', { name: 'Založit účet' }));

    const dip: AccountItem = {
      id: '0193a000-0000-7000-8000-000000000002',
      platform: 'Portu',
      name: 'DIP',
      portfolios: [],
    };
    const create = await respond('POST', '/api/accounts', dip, 201);
    await respond('GET', '/api/accounts', [dip]);

    expect(create.request.body).toEqual({ platform: 'Portu', name: 'DIP' });
    await waitFor(() => {
      expect(uploadAccount().value).toBe(dip.id);
    });
  });

  it('says that a duplicate account name exists', async () => {
    await setup();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Nový účet' }));
    await user.type(screen.getByLabelText(/^Název nového účtu/), 'Klasický');
    await user.click(screen.getByRole('button', { name: 'Založit účet' }));
    await respond('POST', '/api/accounts', null, 409);

    expect(await screen.findByText('Účet s tímto názvem už existuje.')).toBeTruthy();
  });

  it('downloads prices and reloads the state and the runs', async () => {
    await setup();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout teď' }));
    await respond('POST', '/api/price-downloads', { skipped: false, sources: [] } satisfies PriceDownloadItem);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', '/api/import-runs', []);

    expect(screen.queryByText(/Právě běží jiné stažení/)).toBeNull();
  });

  it('says so when another download is running', async () => {
    await setup();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout teď' }));
    await respond('POST', '/api/price-downloads', { skipped: true, sources: [] } satisfies PriceDownloadItem);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', '/api/import-runs', []);

    expect(await screen.findByText(/Právě běží jiné stažení/)).toBeTruthy();
  });

  it('says where the Trading 212 key is set and offers no download without it', async () => {
    await setup();

    const card = screen.getByRole('region', { name: 'Trading 212' });
    expect(within(card).getByText(/Nastavuje se v nasazení/)).toBeTruthy();
    expect(within(card).queryByRole('button', { name: 'Stáhnout teď' })).toBeNull();
  });

  it('asks for a Trading 212 download, follows it until a newer run and reloads the prices and runs', async () => {
    await setup([classic], [], trading212On);
    const card = screen.getByRole('region', { name: 'Trading 212' });

    await userEvent.setup().click(within(card).getByRole('button', { name: 'Stáhnout teď' }));
    await respond('POST', '/api/trading212-downloads', null, 202);
    // Another instance may have taken the request; the card waits for a newer run.
    await respond('GET', '/api/trading212-downloads', trading212On);

    expect(await within(card).findByText(/Stahuji účet Trading 212/)).toBeTruthy();

    const controller = TestBed.inject(HttpTestingController);
    const poll = await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/trading212-downloads' }), {
      timeout: 4000,
    });
    poll.flush({ ...trading212On, lastRun: { ...trading212Run, id: '0193a000-0000-7000-8000-000000000021' } });
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', '/api/import-runs', [trading212Run]);

    await waitFor(() => {
      expect(within(card).queryByText(/Stahuji účet Trading 212/)).toBeNull();
    });
    expect(await screen.findByRole('rowheader', { name: 'Trading 212 · Invest' })).toBeTruthy();
  }, 10_000);

  it('sends to the settings while no wallet address is entered', async () => {
    await setup();

    const card = screen.getByRole('region', { name: 'Trezor' });
    expect(within(card).getByRole('link', { name: 'Zadat adresy v Nastavení' }).getAttribute('href')).toBe('/settings');
    expect(within(card).queryByRole('button', { name: 'Stáhnout teď' })).toBeNull();
  });

  it('lists every warning of the last Trezor download', async () => {
    await setup([classic], [], trading212Off, {
      addresses: 6,
      networks: 5,
      lastRun: walletRun,
      nextDownload: '2026-12-09T11:00:00Z',
      running: false,
    });

    const card = screen.getByRole('region', { name: 'Trezor' });
    const warnings = within(card).getByRole('list', { name: 'Varování' });
    expect(
      within(warnings)
        .getAllByRole('listitem')
        .map((item) => item.textContent.trim()),
    ).toEqual(walletRun.warnings);
    expect(within(card).getByText('6 adres v 5 sítích')).toBeTruthy();
  });
});
