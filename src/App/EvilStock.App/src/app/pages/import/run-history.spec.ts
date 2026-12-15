import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { DataSource, ImportRunItem } from '../../api/generated/model';
import { crypto, respond, run, trading212Run, walletRun } from './fixtures';
import { RunHistory } from './run-history';

function runsUrl(sources: DataSource[]): string {
  return `/api/import-runs?${sources.map((source) => `source=${source}`).join('&')}`;
}

async function setup(sources: DataSource[], runs: ImportRunItem[]) {
  const deleted = vi.fn();
  await render(RunHistory, {
    inputs: { sources },
    on: { deleted },
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  await respond('GET', runsUrl(sources), runs);
  return deleted;
}

describe('RunHistory', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('lists the runs of its sources', async () => {
    await setup(['Portu', 'Trading212'], [run, trading212Run]);

    const table = await screen.findByRole('table', { name: 'Historie běhů' });
    expect(within(table).getByRole('rowheader', { name: 'Portu · Klasický' })).toBeTruthy();
    expect(within(table).getByRole('rowheader', { name: 'Trading 212 · Invest' })).toBeTruthy();
  });

  it('says so when its sources have no run', async () => {
    await setup(['Revolut'], []);

    expect(await screen.findByText('Zatím žádný běh.')).toBeTruthy();
  });

  it('lists a refused upload as Odmítnuto with its reason', async () => {
    await setup(['Revolut'], [{ ...run, source: 'Revolut', accountId: crypto.id, accountName: 'Krypto' }]);

    const row = within(await screen.findByRole('table', { name: 'Historie běhů' })).getByRole('row', {
      name: /Revolut · Krypto/,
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
    await setup(['Blockchain'], [failed]);

    const row = within(await screen.findByRole('table', { name: 'Historie běhů' })).getByRole('row', {
      name: /Blockchain · Hlavní/,
    });
    expect(within(row).getByText('Selhalo')).toBeTruthy();
    expect(within(row).getByText('Žádnou síť se nepodařilo přečíst.')).toBeTruthy();
  });

  it('deletes the latest upload of an account after a confirmation and shows it as Smazáno', async () => {
    const latest: ImportRunItem = { ...run, outcome: 'Succeeded', newRows: 12, error: null, deletable: true };
    const deleted = await setup(['Portu'], [latest]);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: /^Smazat import/ }));
    await user.click(screen.getByRole('button', { name: 'Smazat' }));
    await respond('DELETE', `/api/import-runs/${latest.id}`, null, 204);
    await respond('GET', runsUrl(['Portu']), [{ ...latest, deleted: '2026-12-09T19:50:00Z', deletable: false }]);

    expect(await screen.findByText('Smazáno')).toBeTruthy();
    expect(screen.queryByRole('button', { name: /^Smazat import/ })).toBeNull();
    expect(deleted).toHaveBeenCalledOnce();
  });
});
