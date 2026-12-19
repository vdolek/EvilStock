import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, WalletAddressItem } from '../../api/generated/model';
import { WalletAddresses } from './wallet-addresses';

const trezor: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000004',
  platform: 'Trezor',
  name: 'Hlavní',
  portfolios: [],
};

const addressesUrl = `/api/accounts/${trezor.id}/wallet-addresses`;

const ethereumAddress = '0x1111111111111111111111111111111111111111';

const ethereum: WalletAddressItem = {
  id: '0193a000-0000-7000-8000-000000000040',
  network: 'Ethereum',
  address: ethereumAddress,
};

let http: HttpTestingController | undefined;

async function setup(accounts: AccountItem[] = [], addresses: WalletAddressItem[] = []) {
  await render(WalletAddresses, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  http = TestBed.inject(HttpTestingController);
  const controller = http;
  (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/accounts' }))).flush(accounts);
  if (accounts.length > 0)
    (await waitFor(() => controller.expectOne({ method: 'GET', url: addressesUrl }))).flush(addresses);
  return http;
}

async function addAddress(network: string, address: string) {
  const user = userEvent.setup();
  if (screen.queryByRole('dialog', { name: 'Přidat adresu' }) === null) {
    const open = screen.getByRole('button', { name: 'Přidat adresu' });
    await waitFor(() => {
      expect(open).toHaveProperty('disabled', false);
    });
    await user.click(open);
  }
  const dialog = screen.getByRole('dialog', { name: 'Přidat adresu' });
  await user.selectOptions(within(dialog).getByLabelText(/^Síť/), network);
  await user.type(within(dialog).getByLabelText(/^Adresa/), address);
  await user.click(within(dialog).getByRole('button', { name: 'Přidat adresu' }));
}

describe('WalletAddresses', () => {
  afterEach(() => {
    http?.verify();
    http = undefined;
  });

  it('asks for a Trezor account while there is none', async () => {
    await setup();

    expect(await screen.findByText('Adresy patří k účtu Trezor. Nejdřív ho založte.')).toBeTruthy();
    expect(screen.getByText('Zatím žádná adresa.')).toBeTruthy();
  });

  it('adds an address to the chosen Trezor account and lists it', async () => {
    const controller = await setup([trezor]);

    await addAddress('Ethereum', ethereumAddress);
    const request = await waitFor(() => controller.expectOne({ method: 'POST', url: addressesUrl }));
    request.flush(ethereum, { status: 201, statusText: 'Created' });
    (await waitFor(() => controller.expectOne({ method: 'GET', url: addressesUrl }))).flush([ethereum]);

    expect(request.request.body).toEqual({ network: 'Ethereum', address: ethereumAddress });
    expect(await screen.findByText('Adresa je přidaná.')).toBeTruthy();
    const list = screen.getByRole('table', { name: 'Zadané adresy' });
    expect(within(list).getByText('0x11111111…111111')).toBeTruthy();
  });

  it('shows a refused and a duplicate address at its field', async () => {
    const controller = await setup([trezor], [ethereum]);

    await addAddress('Ethereum', 'abc');
    (await waitFor(() => controller.expectOne({ method: 'POST', url: addressesUrl }))).flush(
      { errors: { Address: ['The address is not one of the network.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    expect(await screen.findByText('Adresa neodpovídá síti Ethereum.')).toBeTruthy();

    const user = userEvent.setup();
    await user.clear(screen.getByLabelText(/^Adresa/));
    await addAddress('Ethereum', ethereumAddress);
    (await waitFor(() => controller.expectOne({ method: 'POST', url: addressesUrl }))).flush(
      {},
      { status: 409, statusText: 'Conflict' },
    );
    expect(await screen.findByText('Tato adresa už je zadaná.')).toBeTruthy();
  });

  it('deletes an address after a confirmation', async () => {
    const controller = await setup([trezor], [ethereum]);
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Smazat adresu Ethereum 0x11111111…111111' }));
    const dialog = screen.getByRole('dialog', { name: 'Smazat adresu?' });
    await user.click(within(dialog).getByRole('button', { name: 'Smazat adresu' }));
    (await waitFor(() => controller.expectOne({ method: 'DELETE', url: `${addressesUrl}/${ethereum.id}` }))).flush(
      null,
      {
        status: 204,
        statusText: 'No Content',
      },
    );
    (await waitFor(() => controller.expectOne({ method: 'GET', url: addressesUrl }))).flush([]);

    expect(await screen.findByText('Zatím žádná adresa.')).toBeTruthy();
  });

  it('creates a Trezor account and chooses it', async () => {
    const controller = await setup([trezor]);
    const user = userEvent.setup();
    const created: AccountItem = { ...trezor, id: '0193a000-0000-7000-8000-000000000005', name: 'Druhý' };

    await user.click(screen.getByRole('button', { name: 'Nový účet Trezor' }));
    await user.type(screen.getByLabelText(/^Název účtu/), 'Druhý');
    await user.click(screen.getByRole('button', { name: 'Založit účet' }));
    const request = await waitFor(() => controller.expectOne({ method: 'POST', url: '/api/accounts' }));
    request.flush(created, { status: 201, statusText: 'Created' });
    (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/accounts' }))).flush([trezor, created]);
    (
      await waitFor(() => controller.expectOne({ method: 'GET', url: `/api/accounts/${created.id}/wallet-addresses` }))
    ).flush([]);

    expect(request.request.body).toEqual({ platform: 'Trezor', name: 'Druhý' });
    await waitFor(() => {
      expect(screen.getByLabelText<HTMLSelectElement>(/^Účet/).value).toBe(created.id);
    });
  });

  it('chooses another account when the chosen one is gone', async () => {
    const controller = await setup([trezor], [ethereum]);
    const other: AccountItem = { ...trezor, id: '0193a000-0000-7000-8000-000000000006', name: 'Jiný' };

    await addAddress('Ethereum', '0x2222222222222222222222222222222222222222');
    (await waitFor(() => controller.expectOne({ method: 'POST', url: addressesUrl }))).flush(
      {},
      { status: 404, statusText: 'Not Found' },
    );
    (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/accounts' }))).flush([other]);
    (
      await waitFor(() => controller.expectOne({ method: 'GET', url: `/api/accounts/${other.id}/wallet-addresses` }))
    ).flush([]);

    expect(await screen.findByText('Účet už neexistuje.')).toBeTruthy();
    expect(await screen.findByText('Jiný', { selector: 'strong' })).toBeTruthy();
  });
});
