import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, DataSource, ImportRunItem, ImportRunPageItem } from '../../api/generated/model';
import { classic, crypto, respond, run, runsPage, runsUrl, trading212Run, walletRun } from './fixtures';
import { RunHistory } from './run-history';

async function setup(
  sources: DataSource[],
  runs: ImportRunItem[] | ImportRunPageItem,
  automatic = false,
  accounts: AccountItem[] = [],
) {
  const deleted = vi.fn();
  await render(RunHistory, {
    inputs: { sources, automatic },
    on: { deleted },
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  await respond('GET', runsUrl(sources, automatic), Array.isArray(runs) ? runsPage(runs) : runs);
  await respond('GET', '/api/accounts', accounts);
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

  it('leaves out the account of a platform that has no other', async () => {
    await setup(['Portu', 'Trading212'], [run, trading212Run], false, [classic]);

    const table = await screen.findByRole('table', { name: 'Historie běhů' });
    expect(within(table).getByRole('rowheader', { name: 'Portu' })).toBeTruthy();
    expect(within(table).getByRole('rowheader', { name: 'Trading 212 · Invest' })).toBeTruthy();
  });

  it('moves to the next page of runs', async () => {
    await setup(['Portu'], runsPage([run], 0, 25));
    const pager = await screen.findByRole('navigation', { name: 'Stránkování' });

    expect(within(pager).getByText('1–20 z 25')).toBeTruthy();
    await userEvent.click(within(pager).getByRole('button', { name: 'Další stránka' }));
    await respond('GET', runsUrl(['Portu'], false, 2), runsPage([trading212Run], 0, 25));

    expect(await within(pager).findByText('21–25 z 25')).toBeTruthy();
    expect(within(pager).getByRole('button', { name: 'Další stránka' })).toHaveProperty('disabled', true);
  });

  it('hides the downloads that added nothing until switched off', async () => {
    await setup(['Trading212'], runsPage([trading212Run], 3), true);
    const hide = await screen.findByRole('switch', { name: 'Skrýt běhy beze změn (3)' });

    await userEvent.click(hide);
    const unchanged: ImportRunItem = { ...trading212Run, id: 'unchanged', started: '2026-12-09T08:00:00Z', newRows: 0 };
    await respond('GET', runsUrl(['Trading212']), runsPage([trading212Run, unchanged], 3, 4));

    const table = screen.getByRole('table', { name: 'Historie běhů' });
    await waitFor(() => {
      expect(within(table).getAllByRole('rowheader', { name: 'Trading 212 · Invest' })).toHaveLength(2);
    });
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

  it.each([
    [403, 'Zdroj odmítl přístup (HTTP 403).'],
    [429, 'Zdroj odmítl příliš mnoho požadavků (HTTP 429).'],
    [503, 'Zdroj neodpověděl nebo odpověděl nečekaně.'],
  ])('says what status %i of a failed download means', async (httpStatus, note) => {
    await setup(
      ['Trading212'],
      [{ ...trading212Run, outcome: 'Failed', error: 'HttpRequestException', httpStatus, warnings: [] }],
    );

    expect(await screen.findByText(note)).toBeTruthy();
  });

  it('offers every warning of a run whose note is its status', async () => {
    await setup(['Yahoo'], [{ ...trading212Run, source: 'Yahoo', outcome: 'Failed', httpStatus: 429 }]);

    expect(await screen.findByRole('button', { name: 'a 1 další' })).toBeTruthy();
  });

  it('lists every warning of a run in a dialog', async () => {
    await setup(['Blockchain'], [walletRun]);

    const row = within(await screen.findByRole('table', { name: 'Historie běhů' })).getByRole('row', {
      name: /Blockchain · Hlavní/,
    });
    await userEvent.click(within(row).getByRole('button', { name: 'a 1 další' }));

    const dialog = screen.getByRole('dialog', { name: 'Varování běhu' });
    expect(
      within(within(dialog).getByRole('list', { name: 'Varování' }))
        .getAllByRole('listitem')
        .map((item) => item.textContent.trim()),
    ).toEqual(walletRun.warnings);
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
    await respond('GET', `/api/import-runs/${latest.id}/deletion`, {
      transactions: 12,
      emptyPortfolios: 1,
      unpairedTransfers: 2,
      purchases: 1,
    });
    const dialog = await screen.findByRole('dialog', { name: 'Smazat import?' });
    expect(await within(dialog).findByText('12 transakcí')).toBeTruthy();
    expect(within(dialog).getByText('1 portfolio, které tím zůstane prázdné')).toBeTruthy();
    expect(within(dialog).getByText('2 spárované přesuny se rozpojí')).toBeTruthy();
    expect(within(dialog).getByText('1 nákup z AnyCoinu bez příchodu')).toBeTruthy();

    await user.click(within(dialog).getByRole('button', { name: 'Smazat import' }));
    await respond('DELETE', `/api/import-runs/${latest.id}`, null, 204);
    await respond(
      'GET',
      runsUrl(['Portu']),
      runsPage([{ ...latest, deleted: '2026-12-09T19:50:00Z', deletable: false }]),
    );

    expect(await screen.findByText('Smazáno')).toBeTruthy();
    expect(screen.queryByRole('button', { name: /^Smazat import/ })).toBeNull();
    expect(deleted).toHaveBeenCalledOnce();
  });

  it('says that the next download brings a deleted download back', async () => {
    const latest: ImportRunItem = { ...trading212Run, deletable: true };
    await setup(['Trading212'], [latest]);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: /^Smazat import/ }));
    await respond('GET', `/api/import-runs/${latest.id}/deletion`, null, 409);

    const dialog = await screen.findByRole('dialog', { name: 'Smazat import?' });
    expect(await within(dialog).findByText('Nepodařilo se zjistit, co se odebere.')).toBeTruthy();
    expect(within(dialog).getByText(/Další stažení přinese jeho transakce znovu/)).toBeTruthy();
  });
});
