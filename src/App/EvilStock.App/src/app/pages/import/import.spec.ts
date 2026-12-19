import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { SourceStatusItem } from '../../api/generated/model';
import { pragueDay } from '../../ui/calendar/day';
import { respond, run, trading212Run } from './fixtures';
import { Import } from './import';

const today = pragueDay(new Date());

const statuses: SourceStatusItem[] = [
  { page: 'Portu', accounts: ['Klasický'], lastRun: run, dataAsOf: '2020-01-02', failed: true, canDownload: false },
  {
    page: 'Trading212',
    accounts: ['Invest'],
    lastRun: { ...trading212Run, outcome: 'Succeeded', newRows: 0 },
    dataAsOf: today,
    nextDownload: '2026-12-15T09:27:00Z',
    failed: false,
    canDownload: true,
  },
  { page: 'Revolut', accounts: [], failed: false, canDownload: false },
  { page: 'Trezor', accounts: [], failed: false, canDownload: false },
  { page: 'EmployeeShares', accounts: [], failed: false, canDownload: false },
  { page: 'Prices', accounts: [], failed: false, canDownload: true },
];

async function setup(items = statuses) {
  await render(Import, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  await respond('GET', '/api/source-statuses', items);
  await respond('GET', '/api/transfers/unpaired?page=1&pageSize=1', { items: [], total: 0 });
}

describe('Import', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('renders', async () => {
    await setup();

    expect(screen.getByRole('heading', { level: 1, name: 'Import' })).toBeTruthy();
    expect(await screen.findByRole('table', { name: 'Zdroje' })).toBeTruthy();
  });

  it('marks each source by its state and counts the sources in order', async () => {
    await setup();
    const table = await screen.findByRole('table', { name: 'Zdroje' });

    expect(within(within(table).getByRole('row', { name: /Portu/ })).getByText('Selhalo')).toBeTruthy();
    expect(within(within(table).getByRole('row', { name: /Trading 212/ })).getByText('V pořádku')).toBeTruthy();
    expect(within(screen.getByRole('region', { name: 'Souhrn' })).getByText('1 z 2')).toBeTruthy();
  });

  it('names the first source in the worst state, as the import mark does', async () => {
    const [portu, trading212, ...rest] = statuses;
    await setup([{ ...portu, failed: false }, { ...trading212, failed: true }, ...rest]);
    const summary = await screen.findByRole('region', { name: 'Souhrn' });

    expect(within(summary).getByText('Trading 212: selhalo')).toBeTruthy();
  });

  it('downloads every source that can download at once', async () => {
    await setup();

    await userEvent.click(await screen.findByRole('button', { name: 'Stáhnout vše teď' }));
    await respond('POST', '/api/trading212-downloads', null, 202);
    await respond('POST', '/api/price-downloads', { skipped: false });
    await respond('GET', '/api/source-statuses', statuses);

    expect(screen.queryByText('Některé stažení se nepodařilo spustit.')).toBeNull();
  });
});
