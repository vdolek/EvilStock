import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, ShareEntriesItem } from '../../api/generated/model';
import { amountScale } from '../../ui/private/amount-scale';
import { EmployeeShares } from './employee-shares';
import { dollarMicros, parseDollars } from './share-entry-dialog';

const account: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000005',
  platform: 'EmployeeShares',
  name: 'Zaměstnavatel',
  portfolios: [],
  share: { symbol: 'SHARE.DE', name: 'Share AG', exchange: 'XETRA', currency: 'EUR' },
};

const entries: ShareEntriesItem = {
  held: 20,
  price: 12,
  priceDay: '2026-10-20',
  rate: 24.5,
  value: 5880,
  entries: [
    {
      id: '0193a000-0000-7000-8000-000000000031',
      day: '2026-10-20',
      kind: 'Sale',
      quantity: 60,
      pricePerShare: 12.4,
      fee: 9.95,
    },
    {
      id: '0193a000-0000-7000-8000-000000000030',
      day: '2026-09-01',
      kind: 'Vesting',
      quantity: 80,
      pricePerShare: null,
      fee: null,
    },
  ],
};

const entriesUrl = `/api/accounts/${account.id}/share-entries`;
const taxYearsUrl = `/api/accounts/${account.id}/share-tax-years`;

async function respond(method: string, url: string, body: unknown, status = 200) {
  const controller = TestBed.inject(HttpTestingController);
  const request = await waitFor(() => controller.expectOne({ method, url }));
  request.flush(body as object, { status, statusText: String(status) });
  return request;
}

async function setup() {
  const changed = vi.fn<() => void>();
  await render(EmployeeShares, {
    providers: [provideHttpClient(), provideHttpClientTesting()],
    on: { changed },
  });
  await respond('GET', '/api/accounts', [account]);
  await respond('GET', entriesUrl, entries);
  await respond('GET', taxYearsUrl, { years: [], defaults: [] });
  return changed;
}

/** Opens the dialog of a new entry once the account is known. */
async function openEntry(user: ReturnType<typeof userEvent.setup>) {
  const button = await screen.findByRole('button', { name: 'Nový zápis' });
  await waitFor(() => {
    expect(button).toHaveProperty('disabled', false);
  });
  await user.click(button);
  return screen.getByRole('dialog', { name: 'Nový zápis' });
}

describe('EmployeeShares', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    localStorage.clear();
    amountScale.set(1);
  });

  it('renders the stock, its value and the entries of the first account', async () => {
    await setup();

    expect(await screen.findByRole('table', { name: 'Zápisy' })).toBeTruthy();
    expect(screen.getByText('5 880 Kč')).toBeTruthy();
    expect(screen.getByText('Cena 12,00 EUR · kurz ČNB 24,500')).toBeTruthy();
  });

  it('keeps new entries closed while the sample amounts show', async () => {
    localStorage.setItem('evilstock.private-mode', 'sample');
    localStorage.setItem('evilstock.private-scale', '2');
    await setup();

    expect(screen.getByRole('button', { name: 'Nový zápis' })).toHaveProperty('disabled', true);
    expect(screen.getByText(/nejde zapisovat/)).toBeTruthy();
  });

  it('finds a stock, verifies it, fills the name and creates the account with its symbol', async () => {
    await setup();
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Nový účet zaměstnaneckých akcií' }));
    const dialog = screen.getByRole('dialog', { name: 'Nový účet zaměstnaneckých akcií' });
    await user.type(within(dialog).getByRole('combobox', { name: /^Akcie/ }), 'acme');
    await respond('GET', '/api/stocks?query=acme', [
      { symbol: 'ACME', name: 'Acme Corp.', exchange: 'NYSE' },
      { symbol: 'ACM.F', name: 'Acme Corp.', exchange: 'Frankfurt' },
    ]);
    await user.keyboard('{ArrowDown}{Enter}');
    await respond('GET', '/api/stocks/ACM.F', {
      symbol: 'ACM.F',
      name: 'Acme Corp.',
      exchange: 'Frankfurt',
      currency: 'EUR',
      price: 7.5,
      priceDay: '2026-12-16',
      heldIn: [],
    });

    expect(await within(dialog).findByText('Ověřeno u Yahoo')).toBeTruthy();
    expect(within(dialog).getByLabelText(/^Název účtu/)).toHaveProperty('value', 'Acme Corp.');

    await user.click(within(dialog).getByRole('button', { name: 'Založit účet' }));
    const created = await respond(
      'POST',
      '/api/accounts',
      { ...account, id: '0193a000-0000-7000-8000-000000000006' },
      201,
    );
    await respond('GET', '/api/accounts', [account]);

    expect(created.request.body).toEqual({ platform: 'EmployeeShares', name: 'Acme Corp.', shareSymbol: 'ACM.F' });
  });

  it('verifies the typed symbol when Enter comes before the search of the new text', async () => {
    await setup();
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Nový účet zaměstnaneckých akcií' }));
    const dialog = screen.getByRole('dialog', { name: 'Nový účet zaměstnaneckých akcií' });
    const box = within(dialog).getByRole('combobox', { name: /^Akcie/ });
    await user.type(box, 'sap');
    await respond('GET', '/api/stocks?query=sap', [{ symbol: 'SAP', name: 'SAP SE', exchange: 'NYSE' }]);
    await within(dialog).findByRole('option');
    await user.type(box, '.de{Enter}');

    await respond('GET', '/api/stocks/SAP.DE', { title: 'Not found' }, 404);
    expect(await within(dialog).findByText('Yahoo akcii SAP.DE nezná nebo k ní nemá ceny.')).toBeTruthy();
  });

  it('says why Yahoo refused a typed symbol and keeps the account uncreated', async () => {
    await setup();
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Nový účet zaměstnaneckých akcií' }));
    const dialog = screen.getByRole('dialog', { name: 'Nový účet zaměstnaneckých akcií' });
    await user.type(within(dialog).getByRole('combobox', { name: /^Akcie/ }), 'x{Enter}');
    await respond(
      'GET',
      '/api/stocks/X',
      {
        title: 'The stock cannot be held',
        detail: 'X se obchoduje v GBP. Zatím jdou jen akcie v korunách, eurech a dolarech.',
      },
      422,
    );

    expect(await within(dialog).findByText(/X se obchoduje v GBP/)).toBeTruthy();
    expect(within(dialog).getByRole('button', { name: 'Založit účet' })).toHaveProperty('disabled', true);
  });

  it('records a sale with a decimal comma, reloads the entries and announces the change', async () => {
    const changed = await setup();
    const user = userEvent.setup();

    await openEntry(user);
    await user.click(await screen.findByRole('button', { name: 'Prodej' }));
    await user.type(screen.getByLabelText(/^Počet kusů/), '10');
    await user.type(screen.getByLabelText(/^Cena za kus/), '12,5');
    await user.type(screen.getByLabelText(/^Poplatek/), '1,25');
    await user.click(screen.getByRole('button', { name: 'Zapsat prodej' }));

    const sale = await respond('POST', `/api/accounts/${account.id}/share-sales`, entries.entries[0], 201);
    await respond('GET', entriesUrl, entries);
    await respond('GET', taxYearsUrl, { years: [], defaults: [] });

    expect(screen.queryByRole('dialog')).toBeNull();
    expect(sale.request.body).toEqual(expect.objectContaining({ quantity: 10, pricePerShare: 12.5, fee: 1.25 }));
    expect(changed).toHaveBeenCalledOnce();
  });

  it('sells a fraction of a share and vests whole shares only', async () => {
    await setup();
    const user = userEvent.setup();

    await openEntry(user);
    await user.type(screen.getByLabelText(/^Počet kusů/), '2,5');
    await user.tab();
    expect(await screen.findByText('Zadejte celé kladné číslo do milionu.')).toBeTruthy();

    await user.click(screen.getByRole('button', { name: 'Prodej' }));
    await user.type(screen.getByLabelText(/^Cena za kus/), '12');
    await user.click(screen.getByRole('button', { name: 'Zapsat prodej' }));

    const sale = await respond('POST', `/api/accounts/${account.id}/share-sales`, entries.entries[0], 201);
    await respond('GET', entriesUrl, entries);
    await respond('GET', taxYearsUrl, { years: [], defaults: [] });

    expect(sale.request.body).toEqual(expect.objectContaining({ quantity: 2.5 }));
  });

  it('compares the fee with the proceeds exactly', async () => {
    await setup();
    const user = userEvent.setup();

    await openEntry(user);
    await user.click(await screen.findByRole('button', { name: 'Prodej' }));
    await user.type(screen.getByLabelText(/^Počet kusů/), '3');
    await user.type(screen.getByLabelText(/^Cena za kus/), '0,1');
    await user.type(screen.getByLabelText(/^Poplatek/), '0,3');
    await user.click(screen.getByRole('button', { name: 'Zapsat prodej' }));

    expect(await screen.findByText('Poplatek musí být menší než výnos prodeje.')).toBeTruthy();
  });

  it('shows the reason the server refused an entry', async () => {
    await setup();
    const user = userEvent.setup();

    await openEntry(user);
    await user.click(await screen.findByRole('button', { name: 'Prodej' }));
    await user.type(screen.getByLabelText(/^Počet kusů/), '250');
    await user.type(screen.getByLabelText(/^Cena za kus/), '10');
    await user.click(screen.getByRole('button', { name: 'Zapsat prodej' }));
    await respond(
      'POST',
      `/api/accounts/${account.id}/share-sales`,
      {
        title: 'The account would hold fewer than no shares',
        detail: 'K 14. 12. 2026 je v držení 20 ks, prodat 250 ks nejde.',
      },
      409,
    );

    expect(await screen.findByText('Zápis odmítnut, nic se neuložilo.')).toBeTruthy();
    expect(screen.getByText(/prodat 250 ks nejde/)).toBeTruthy();
  });

  it('says an entry may be saved when the server did not answer, and reloads the entries', async () => {
    await setup();
    const user = userEvent.setup();

    await openEntry(user);
    await user.type(await screen.findByLabelText(/^Počet kusů/), '40');
    await user.click(screen.getByRole('button', { name: 'Zapsat přidělení' }));
    const controller = TestBed.inject(HttpTestingController);
    const request = await waitFor(() =>
      controller.expectOne({ method: 'POST', url: `/api/accounts/${account.id}/share-vestings` }),
    );
    request.error(new ProgressEvent('error'));
    await respond('GET', entriesUrl, entries);
    await respond('GET', taxYearsUrl, { years: [], defaults: [] });

    expect(await screen.findByText('Zápis se možná neuložil.')).toBeTruthy();
  });

  it('deletes an entry after a confirmation and shows why a delete was refused', async () => {
    const changed = await setup();
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Smazat zápis z 1. 9. 2026' }));
    const dialog = screen.getByRole('dialog', { name: 'Smazat zápis?' });
    await user.click(within(dialog).getByRole('button', { name: 'Smazat zápis' }));
    await respond(
      'DELETE',
      `${entriesUrl}/${entries.entries[1]?.id ?? ''}`,
      {
        title: 'The account would hold fewer than no shares',
        detail: 'Bez přidělení z 1. 9. 2026 by prodej z 20. 10. 2026 neměl dost kusů.',
      },
      409,
    );
    // A refused delete reads the list anew: the entry may have changed or gone.
    await respond('GET', entriesUrl, entries);

    expect(await within(dialog).findByText('Zápis nejde smazat.')).toBeTruthy();
    expect(changed).not.toHaveBeenCalled();

    await user.click(within(dialog).getByRole('button', { name: 'Zrušit' }));
    await user.click(screen.getByRole('button', { name: 'Smazat zápis z 20. 10. 2026' }));
    await user.click(within(dialog).getByRole('button', { name: 'Smazat zápis' }));
    await respond('DELETE', `${entriesUrl}/${entries.entries[0]?.id ?? ''}`, null, 204);
    await respond('GET', entriesUrl, { held: 80, entries: [entries.entries[1]] });
    await respond('GET', taxYearsUrl, { years: [], defaults: [] });

    expect(await screen.findByText('80 ks')).toBeTruthy();
    expect(changed).toHaveBeenCalledOnce();
  });
});

describe('dollars typed by the user', () => {
  it('reads a decimal comma or point with at most 6 decimals', () => {
    expect(parseDollars('12,40')).toBe(12.4);
    expect(parseDollars('1 000.5')).toBe(1000.5);
    expect(parseDollars('0,1234567')).toBeUndefined();
    expect(parseDollars('-1')).toBeUndefined();
  });

  it('reads an amount in exact millionths of a dollar', () => {
    expect(dollarMicros('0,1')).toBe(100_000n);
    expect(dollarMicros('12')).toBe(12_000_000n);
    expect(dollarMicros('0,1234567')).toBeUndefined();
  });
});
