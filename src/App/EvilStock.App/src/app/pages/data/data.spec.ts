import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type {
  AccountItem,
  ImportRunItem,
  PortuImportItem,
  PriceDownloadItem,
  PriceDownloadStateItem,
} from '../../api/generated/model';
import { Data } from './data';

const classic: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [],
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

let http: HttpTestingController | undefined;

async function respond(method: string, url: string, body: unknown, status = 200) {
  const controller = http ?? TestBed.inject(HttpTestingController);
  const request = await waitFor(() => controller.expectOne({ method, url }));
  request.flush(body as object, { status, statusText: String(status) });
  return request;
}

async function setup(accounts: AccountItem[] = [classic], runs: ImportRunItem[] = []) {
  await render(Data, { providers: [provideHttpClient(), provideHttpClientTesting()] });
  http = TestBed.inject(HttpTestingController);
  await respond('GET', '/api/accounts', accounts);
  await respond('GET', '/api/price-downloads', state);
  await respond('GET', '/api/import-runs', runs);
}

async function chooseFile(file = new File(['Datum;Portfolio'], 'portu.csv', { type: 'text/csv' })) {
  await userEvent.setup().upload(screen.getByLabelText(/Vybrat soubor/), file);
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

  it('deletes the latest upload of an account after a confirmation and shows it as Smazáno', async () => {
    const latest: ImportRunItem = { ...run, outcome: 'Succeeded', newRows: 12, error: null, deletable: true };
    await setup([classic], [latest]);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: /^Smazat import/ }));
    expect(screen.getByText('Smazat import a vše, co přidal?')).toBeTruthy();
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
      expect(screen.getByRole<HTMLSelectElement>('combobox', { name: /Účet/ }).value).toBe(dip.id);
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
});
