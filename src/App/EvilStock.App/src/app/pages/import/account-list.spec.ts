import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountDeletionItem, AccountItem, Platform } from '../../api/generated/model';
import { AccountList } from './account-list';
import { classic, respond } from './fixtures';

const pension: AccountItem = { ...classic, id: '0193a000-0000-7000-8000-000000000009', name: 'DIP' };
const invest: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000002',
  platform: 'Trading212',
  name: 'Invest',
  portfolios: [],
};

const deletion: AccountDeletionItem = {
  portfolios: 2,
  transactions: 140,
  importRuns: 3,
  walletAddresses: 0,
  unpairedTransfers: 1,
  purchases: 0,
};

async function setup(platform: Platform, accounts: AccountItem[], renamable = true) {
  const changed = vi.fn();
  await render(AccountList, {
    inputs: { platform, renamable },
    on: { changed },
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  await respond('GET', '/api/accounts', accounts);
  return changed;
}

describe('AccountList', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('lists the accounts of its platform', async () => {
    await setup('Portu', [classic, pension, invest]);

    const list = await screen.findByRole('list', { name: 'Účty' });
    expect(
      within(list)
        .getAllByRole('listitem')
        .map((item) => item.textContent.trim().split(/\s+/)[0]),
    ).toEqual(['Klasický', 'DIP']);
  });

  it('renames an account', async () => {
    const changed = await setup('Portu', [classic]);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Přejmenovat účet Klasický' }));
    const dialog = await screen.findByRole('dialog', { name: 'Přejmenovat účet' });
    const name = within(dialog).getByRole('textbox', { name: /Název účtu/ });
    await user.clear(name);
    await user.type(name, 'Hlavní');
    await user.click(within(dialog).getByRole('button', { name: 'Uložit' }));
    const request = await respond('PUT', `/api/accounts/${classic.id}`, { ...classic, name: 'Hlavní' });
    await respond('GET', '/api/accounts', [{ ...classic, name: 'Hlavní' }]);

    expect(request.request.body).toEqual({ name: 'Hlavní' });
    expect(await screen.findByText('Hlavní')).toBeTruthy();
    expect(changed).toHaveBeenCalledOnce();
  });

  it('offers no rename of a Trading 212 account', async () => {
    await setup('Trading212', [invest], false);

    expect(await screen.findByRole('button', { name: 'Smazat účet Invest' })).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Přejmenovat účet Invest' })).toBeNull();
  });

  it('deletes an account after a confirmation that says what goes', async () => {
    const changed = await setup('Portu', [classic, pension]);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Smazat účet Klasický' }));
    await respond('GET', `/api/accounts/${classic.id}/deletion`, deletion);
    const dialog = await screen.findByRole('dialog', { name: 'Smazat účet?' });
    expect(within(dialog).getByText('140 transakcí')).toBeTruthy();
    expect(within(dialog).getByText('1 přesun z jiného účtu se rozpojí')).toBeTruthy();

    await user.click(within(dialog).getByRole('button', { name: 'Smazat účet' }));
    await respond('DELETE', `/api/accounts/${classic.id}`, null, 204);
    await respond('GET', '/api/accounts', [pension]);

    expect(screen.queryByRole('dialog', { name: 'Smazat účet?' })).toBeNull();
    expect(changed).toHaveBeenCalledOnce();
  });

  it('says that a running download keeps the account', async () => {
    await setup('Trading212', [invest], false);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Smazat účet Invest' }));
    await respond('GET', `/api/accounts/${invest.id}/deletion`, deletion);
    const dialog = await screen.findByRole('dialog', { name: 'Smazat účet?' });
    await user.click(within(dialog).getByRole('button', { name: 'Smazat účet' }));
    await respond('DELETE', `/api/accounts/${invest.id}`, null, 409);

    expect(await within(dialog).findByText('Právě probíhá stahování. Smažte účet po jeho dokončení.')).toBeTruthy();
  });
});
