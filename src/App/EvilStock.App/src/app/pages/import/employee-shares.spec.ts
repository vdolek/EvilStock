import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, ShareEntriesItem } from '../../api/generated/model';
import { EmployeeShares } from './employee-shares';
import { dollarMicros, parseDollars } from './share-entry-dialog';

const ibi: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000005',
  platform: 'EmployeeShares',
  name: 'Zaměstnavatel',
  portfolios: [],
};

const entries: ShareEntriesItem = {
  held: 20,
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

const entriesUrl = `/api/accounts/${ibi.id}/share-entries`;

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
  await respond('GET', '/api/accounts', [ibi]);
  await respond('GET', entriesUrl, entries);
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
  });

  it('renders the entries of the first IBI account', async () => {
    await setup();

    expect(await screen.findByRole('table', { name: 'Zápisy' })).toBeTruthy();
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

    const sale = await respond('POST', `/api/accounts/${ibi.id}/share-sales`, entries.entries[0], 201);
    await respond('GET', entriesUrl, entries);

    expect(screen.queryByRole('dialog')).toBeNull();
    expect(sale.request.body).toEqual(expect.objectContaining({ quantity: 10, pricePerShare: 12.5, fee: 1.25 }));
    expect(changed).toHaveBeenCalledOnce();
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
      `/api/accounts/${ibi.id}/share-sales`,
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
      controller.expectOne({ method: 'POST', url: `/api/accounts/${ibi.id}/share-vestings` }),
    );
    request.error(new ProgressEvent('error'));
    await respond('GET', entriesUrl, entries);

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
