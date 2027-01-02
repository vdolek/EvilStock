import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem } from '../../api/generated/model';
import { AccountUpload, type UploadSource } from './account-upload';
import {
  anyCoinImported,
  chooseFile,
  classic,
  crypto,
  imported,
  respond,
  revolutImported,
  trezorImported,
  wallet,
} from './fixtures';

async function setup(sources: UploadSource[], accounts: AccountItem[] = [classic]) {
  const uploaded = vi.fn();
  await render(AccountUpload, {
    inputs: { sources },
    on: { uploaded },
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  await respond('GET', '/api/accounts', accounts);
  return uploaded;
}

const family: AccountItem = { ...wallet, id: '0193a000-0000-7000-8000-000000000005', name: 'Rodina' };

/** The card names the platform's only account in place of a choice. */
async function soleAccount(name: string) {
  const card = screen.getByRole('region', { name: 'Nahrát soubor' });
  expect(await within(card).findByText(`Do účtu ${name}`)).toBeTruthy();
  expect(within(card).queryByRole('combobox', { name: /Účet/ })).toBeNull();
}

/** The account select of the upload card. */
function uploadAccount() {
  return within(screen.getByRole('region', { name: 'Nahrát soubor' })).getByRole<HTMLSelectElement>('combobox', {
    name: /Účet/,
  });
}

describe('AccountUpload', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('offers no choice of file for a single source', async () => {
    await setup(['Portu']);

    expect(screen.queryByRole('group', { name: 'Zdroj' })).toBeNull();
    expect(screen.queryByRole('button', { name: 'Výpis Revolut' })).toBeNull();
  });

  it('uploads the file to the only account and shows the result', async () => {
    const uploaded = await setup(['Portu']);
    await soleAccount('Klasický');
    await chooseFile();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Nahrát' }));
    const upload = await respond('POST', `/api/accounts/${classic.id}/portu-imports`, imported, 201);

    expect((upload.request.body as FormData).get('file')).toBeInstanceOf(File);
    const result = await screen.findByRole('dialog');
    expect(within(result).getByText(/Data účtu Portu jsou k/)).toBeTruthy();
    expect(within(result).getByText('3 přesuny spárovány', { exact: false })).toBeTruthy();
    expect(within(result).getByText('14. 3. 2025: převod CZK z Akciové do DIP')).toBeTruthy();
    expect(within(result).getByText(/Fond XYZW nemá zdroj ceny/)).toBeTruthy();
    expect(uploaded).toHaveBeenCalledOnce();
  });

  it('uploads a Revolut statement to the Revolut account and shows its rows', async () => {
    await setup(['Revolut'], [classic, crypto]);

    await soleAccount('Krypto');
    await chooseFile(new File(['Symbol,Type'], 'revolut.csv', { type: 'text/csv' }));
    await userEvent.setup().click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond('POST', `/api/accounts/${crypto.id}/revolut-imports`, revolutImported, 201);

    const result = await screen.findByRole('dialog');
    expect(within(result).getByText(/Data účtu Revolut jsou k/)).toBeTruthy();
    expect(within(result).getByText('Nové řádky')).toBeTruthy();
    expect(within(result).getByText(/Mince XYZ nemá zdroj ceny/)).toBeTruthy();
  });

  it('uploads several Trezor Suite exports at once and lists the first unpaired transfers', async () => {
    await setup(['AnyCoin', 'Trezor'], [wallet]);
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Trezor Suite' }));
    await soleAccount('Peněženka');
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

    const sent = (upload.request.body as FormData).getAll('files').map((file) => (file as File).name);
    expect(sent).toEqual(['bitcoin.csv', 'solana.csv']);
    const result = await screen.findByRole('dialog');
    expect(within(result).getByText('Soubory uloženy.')).toBeTruthy();
    expect(within(result).getByText(/Data účtu Trezor jsou k/)).toBeTruthy();
    expect(within(result).getAllByText(/: příchod BTC do BTC/)).toHaveLength(5);
    expect(within(result).getByText('a další 2')).toBeTruthy();
    expect(within(result).getByText('Tokeny ABC a DEF nemají zdroj ceny a neuložily se.')).toBeTruthy();
  });

  it('refuses more Trezor Suite exports than one upload takes until one is removed', async () => {
    await setup(['AnyCoin', 'Trezor'], [wallet]);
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
    await setup(['AnyCoin', 'Trezor'], [wallet]);
    const user = userEvent.setup();

    await soleAccount('Peněženka');
    await chooseFile(new File(['UID,DATE'], 'anycoin.csv', { type: 'text/csv' }));
    await user.click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond('POST', `/api/accounts/${wallet.id}/anycoin-imports`, anyCoinImported, 201);

    const result = await screen.findByRole('dialog');
    expect(within(result).getByText(/k účtu Trezor\./)).toBeTruthy();
    expect(within(result).queryByText(/Data účtu/)).toBeNull();
    expect(within(result).getByText(/1 nákup čeká na příchod do peněženky/)).toBeTruthy();
    expect(within(result).getByText('9. 12. 2026: ETH')).toBeTruthy();
  });

  it('closes the result and keeps the chosen account', async () => {
    await setup(['AnyCoin', 'Trezor'], [wallet, family]);
    const user = userEvent.setup();
    await waitFor(() => {
      expect(uploadAccount().value).toBe(wallet.id);
    });
    expect(screen.getByRole('option', { name: 'Trezor · Rodina' })).toBeTruthy();
    await user.selectOptions(uploadAccount(), family.id);
    await chooseFile(new File(['UID,DATE'], 'anycoin.csv', { type: 'text/csv' }));
    await user.click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond('POST', `/api/accounts/${family.id}/anycoin-imports`, anyCoinImported, 201);
    await screen.findByRole('dialog');

    await user.click(screen.getByRole('button', { name: 'Hotovo' }));

    expect(screen.queryByRole('dialog')).toBeNull();
    expect(uploadAccount().value).toBe(family.id);
  });

  it('shows the reason of a refused file', async () => {
    const uploaded = await setup(['Portu']);
    await chooseFile();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond(
      'POST',
      `/api/accounts/${classic.id}/portu-imports`,
      { errors: { file: ['Řádek 3: Neznámý typ transakce.'] } },
      400,
    );

    expect((await screen.findByRole('alert')).textContent).toContain('Řádek 3: Neznámý typ transakce.');
    expect(uploaded).toHaveBeenCalledOnce();
  });

  it('asks before a file that lacks stored rows and sends it again confirmed', async () => {
    const uploaded = await setup(['Portu']);
    const user = userEvent.setup();
    const url = `/api/accounts/${classic.id}/portu-imports`;
    await chooseFile();
    await user.click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond(
      'POST',
      url,
      {
        missingRows: 2,
        newRows: 5,
        missing: [{ day: '2026-03-12', kind: 'Buy', portfolio: 'Akciové', symbol: 'XYZW', quantity: 4.2 }],
      },
      409,
    );

    const dialog = await screen.findByRole('dialog', { name: 'Nahrát soubor?' });
    expect(within(dialog).getByText('Nákup XYZW · Akciové')).toBeTruthy();
    expect(within(dialog).getByText('a další 1')).toBeTruthy();
    expect(uploaded, 'nothing is stored yet').not.toHaveBeenCalled();

    await user.click(within(dialog).getByRole('button', { name: 'Přesto nahrát' }));
    const confirmed = await respond('POST', url, imported, 201);

    expect((confirmed.request.body as FormData).get('acceptMissing')).toBe('true');
    expect(await screen.findByRole('dialog', { name: 'Import je hotový' })).toBeTruthy();
    expect(uploaded).toHaveBeenCalledOnce();
  });

  it('refuses a file over 5 MB before sending it', async () => {
    await setup(['Portu']);
    const large = new File(['x'], 'velky.csv', { type: 'text/csv' });
    Object.defineProperty(large, 'size', { value: 5 * 1024 * 1024 + 1 });

    await chooseFile(large);
    await userEvent.setup().click(screen.getByRole('button', { name: 'Nahrát' }));

    expect(await screen.findByText(/je větší než 5 MB/)).toBeTruthy();
  });

  it('creates an account and chooses it', async () => {
    await setup(['Portu'], []);
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Nový účet' }));
    await user.type(screen.getByLabelText(/^Název účtu/), 'DIP');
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
    await soleAccount('DIP');
  });

  it('says that a duplicate account name exists', async () => {
    await setup(['Portu']);
    const user = userEvent.setup();
    await soleAccount('Klasický');

    await user.click(screen.getByRole('button', { name: 'Nový účet' }));
    await user.type(screen.getByLabelText(/^Název účtu/), 'Klasický');
    await user.click(screen.getByRole('button', { name: 'Založit účet' }));
    await respond('POST', '/api/accounts', null, 409);

    expect(await screen.findByText('Účet s tímto názvem už existuje.')).toBeTruthy();
  });
});
