import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, WalletAddressItem } from '../../api/generated/model';
import { Settings } from './settings';

const url = '/api/auth/password';

const trezor: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000004',
  platform: 'Trezor',
  name: 'Hlavní',
  portfolios: [],
};

const addressesUrl = `/api/accounts/${trezor.id}/wallet-addresses`;

const ethereum: WalletAddressItem = {
  id: '0193a000-0000-7000-8000-000000000040',
  network: 'Ethereum',
  address: '0x1111111111111111111111111111111111111111',
};

let http: HttpTestingController | undefined;

async function setup(accounts: AccountItem[] = [], addresses: WalletAddressItem[] = []) {
  await render(Settings, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  http = TestBed.inject(HttpTestingController);
  const controller = http;
  // The tag card and the wallet card each read the accounts.
  const accountReads = await waitFor(() => {
    const found = controller.match({ method: 'GET', url: '/api/accounts' });
    expect(found).toHaveLength(2);
    return found;
  });
  for (const request of accountReads) request.flush(accounts);
  (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/tags' }))).flush([]);
  if (accounts.length > 0)
    (await waitFor(() => controller.expectOne({ method: 'GET', url: addressesUrl }))).flush(addresses);
  return http;
}

async function addAddress(network: string, address: string) {
  const user = userEvent.setup();
  await user.selectOptions(screen.getByLabelText(/^Síť/), network);
  await user.type(screen.getByLabelText(/^Adresa/), address);
  await user.click(screen.getByRole('button', { name: 'Přidat adresu' }));
}

async function change(current: string, fresh: string, repeated = fresh) {
  const user = userEvent.setup();
  await user.type(screen.getByLabelText(/^Současné heslo/), current);
  await user.type(screen.getByLabelText(/^Nové heslo\b(?! znovu)/), fresh);
  await user.type(screen.getByLabelText(/^Nové heslo znovu/), repeated);
  await user.click(screen.getByRole('button', { name: 'Změnit heslo' }));
}

async function respond(controller: HttpTestingController, status: number, body: object | null = null) {
  const request = await waitFor(() => controller.expectOne({ method: 'PUT', url }));
  request.flush(body, { status, statusText: String(status) });
  return request;
}

describe('Settings', () => {
  afterEach(() => {
    http?.verify();
    http = undefined;
  });

  it('renders', async () => {
    await setup();

    expect(screen.getByRole('heading', { level: 1, name: 'Nastavení' })).toBeTruthy();
  });

  it('sends nothing when the repeated password differs', async () => {
    await setup();

    await change('soucasne-heslo', 'nove-heslo-1234', 'nove-heslo-9999');

    expect(await screen.findByText('Hesla se neshodují.')).toBeTruthy();
  });

  it('sends nothing for a new password shorter than 12 characters', async () => {
    await setup();

    await change('soucasne-heslo', 'kratke');

    expect(await screen.findByText('Nové heslo musí mít aspoň 12 znaků.')).toBeTruthy();
  });

  it('changes the password, reports it and empties the form', async () => {
    const controller = await setup();

    await change('soucasne-heslo', 'nove-heslo-1234');
    const request = await respond(controller, 204);

    expect(request.request.body).toEqual({ currentPassword: 'soucasne-heslo', newPassword: 'nove-heslo-1234' });
    expect((await screen.findByRole('status')).textContent).toContain('Heslo je změněné.');
    expect(screen.getByLabelText<HTMLInputElement>(/^Současné heslo/).value).toBe('');
  });

  it('shows a wrong current password at its field', async () => {
    const controller = await setup();

    await change('spatne-heslo', 'nove-heslo-1234');
    await respond(controller, 400, { errors: { CurrentPassword: ['The current password does not match.'] } });

    expect(await screen.findByText('Současné heslo nesouhlasí.')).toBeTruthy();
    expect(screen.getByLabelText(/^Současné heslo/).getAttribute('aria-invalid')).toBe('true');
  });

  it('reports a locked account', async () => {
    const controller = await setup();

    await change('spatne-heslo', 'nove-heslo-1234');
    await respond(controller, 423);

    expect((await screen.findByRole('alert')).textContent).toContain('dočasně zamčené');
  });

  it('asks for a Trezor account while there is none', async () => {
    await setup();

    expect(await screen.findByLabelText(/^Název nového účtu Trezor/)).toBeTruthy();
    expect(screen.getByText('Zatím žádná adresa.')).toBeTruthy();
  });

  it('adds an address to the chosen Trezor account and lists it', async () => {
    const controller = await setup([trezor]);

    await addAddress('Ethereum', ethereum.address);
    const request = await waitFor(() => controller.expectOne({ method: 'POST', url: addressesUrl }));
    request.flush(ethereum, { status: 201, statusText: 'Created' });
    (await waitFor(() => controller.expectOne({ method: 'GET', url: addressesUrl }))).flush([ethereum]);

    expect(request.request.body).toEqual({ network: 'Ethereum', address: ethereum.address });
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
    await addAddress('Ethereum', ethereum.address);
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
    await user.click(screen.getByRole('button', { name: 'Smazat' }));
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
    await user.type(screen.getByLabelText(/^Název nového účtu Trezor/), 'Druhý');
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

    await waitFor(() => {
      expect(screen.getByLabelText<HTMLSelectElement>(/^Účet/).value).toBe(other.id);
    });
  });
});
