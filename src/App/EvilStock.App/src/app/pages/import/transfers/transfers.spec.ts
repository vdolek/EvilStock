import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type {
  ConfirmedTransferItem,
  ConfirmedTransferPageItem,
  OpenTransferItem,
  OpenTransferPageItem,
  PairedTransferPageItem,
} from '../../../api/generated/model';
import { respond, respondAll } from '../fixtures';
import { Transfers } from './transfers';

const unpairedUrl = '/api/transfers/unpaired?page=1&pageSize=20';
const confirmedUrl = '/api/transfers/confirmed?page=1&pageSize=20';
const pairedUrl = '/api/transfers/paired?page=1&pageSize=20';

const sent: OpenTransferItem = {
  transactionId: '0193a000-0000-7000-8000-000000000301',
  day: '2026-08-31',
  portfolio: 'Trezor',
  account: 'Trezor',
  platform: 'Trezor',
  kind: 'TransferOut',
  symbol: 'XRP',
  quantity: 2.5,
  value: 1250,
  explorerUrl: null,
  counterparty: null,
  exchangeCandidates: [
    {
      transactionId: '0193a000-0000-7000-8000-000000000302',
      day: '2026-08-31',
      portfolio: 'Trezor',
      symbol: 'BNB',
      quantity: 0.25,
      value: 1240,
    },
    {
      transactionId: '0193a000-0000-7000-8000-000000000303',
      day: '2026-09-01',
      portfolio: 'Trezor',
      symbol: 'ETH',
      quantity: 0.01,
      value: 1100,
    },
  ],
};

const received: OpenTransferItem = {
  ...sent,
  transactionId: '0193a000-0000-7000-8000-000000000304',
  kind: 'TransferIn',
  symbol: 'BTC',
  exchangeCandidates: [],
};

const exchanged: ConfirmedTransferItem = { ...sent, value: null, exchangedFor: 'BNB' };

const unpairedPage = (items: OpenTransferItem[]): OpenTransferPageItem => ({ items, total: items.length });
const confirmedPage = (items: ConfirmedTransferItem[]): ConfirmedTransferPageItem => ({ items, total: items.length });

const pairedPage: PairedTransferPageItem = {
  items: [
    {
      transactionId: '0193a000-0000-7000-8000-000000000305',
      day: '2026-09-20',
      from: { portfolio: 'Trezor', account: 'Trezor', platform: 'Trezor' },
      to: { portfolio: 'Trezor', account: 'Trezor', platform: 'Trezor' },
      symbol: 'BTC',
      quantity: 0.004,
      value: 8100,
      explorerUrl: 'https://mempool.space/tx/ab12',
      paid: 8000,
    },
  ],
  total: 1,
};

async function setup(unpaired = [sent, received], confirmed: ConfirmedTransferItem[] = []) {
  await render(Transfers, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  await respondAll(unpairedUrl, unpairedPage(unpaired));
  await respond('GET', confirmedUrl, confirmedPage(confirmed));
  await respond('GET', pairedUrl, pairedPage);
  await respondAll('/api/transfers/unpaired?page=1&pageSize=1', unpairedPage(unpaired));
  await respondAll('/api/source-statuses', []);
  await respondAll('/api/accounts', []);
}

/** The reload of every list and of the navigation after a decision. */
async function reloaded(unpaired: OpenTransferItem[], confirmed: ConfirmedTransferItem[]) {
  await respondAll(unpairedUrl, unpairedPage(unpaired));
  await respond('GET', confirmedUrl, confirmedPage(confirmed));
  await respond('GET', pairedUrl, pairedPage);
  await respondAll('/api/transfers/unpaired?page=1&pageSize=1', unpairedPage(unpaired));
  await respondAll('/api/source-statuses', []);
}

describe('Transfers', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('renders', async () => {
    await setup();

    expect(screen.getByRole('heading', { level: 1, name: 'Přesuny' })).toBeTruthy();
    expect(await screen.findByRole('table', { name: 'Nespárované přesuny' })).toBeTruthy();
    expect(screen.getByText('Nákup BTC')).toBeTruthy();
  });

  it('confirms a transfer in as a deposit and reloads every list', async () => {
    await setup();
    const table = await screen.findByRole('table', { name: 'Nespárované přesuny' });

    await userEvent.click(within(table).getByRole('button', { name: 'Je to vklad' }));
    await respond('PUT', `/api/transactions/${received.transactionId}/confirmation`, null, 204);
    await reloaded([sent], [{ ...received, exchangedFor: null }]);

    expect(await screen.findByRole('table', { name: 'Potvrzené přesuny' })).toBeTruthy();
    expect(screen.getByText('Vklad')).toBeTruthy();
  });

  it('pairs a transfer out with the arrival chosen in the dialog as an exchange', async () => {
    await setup();
    const user = userEvent.setup();
    const table = await screen.findByRole('table', { name: 'Nespárované přesuny' });

    await user.click(within(table).getByRole('button', { name: 'Je to výměna' }));
    const dialog = screen.getByRole('dialog', { name: 'Je to výměna' });
    await user.click(within(dialog).getByRole('radio', { name: /Příchod ETH/ }));
    await user.click(within(dialog).getByRole('button', { name: 'Potvrdit výměnu' }));
    const request = await respond('PUT', `/api/transactions/${sent.transactionId}/exchange`, null, 204);
    await reloaded([received], [exchanged]);

    expect(request.request.body).toEqual({ transferInId: '0193a000-0000-7000-8000-000000000303' });
  });

  it('takes back a decision and says so when it fails', async () => {
    await setup([], [exchanged]);
    const table = await screen.findByRole('table', { name: 'Potvrzené přesuny' });
    expect(within(table).getByText('Výměna za BNB')).toBeTruthy();

    await userEvent.click(within(table).getByRole('button', { name: 'Vrátit' }));
    await respond('DELETE', `/api/transactions/${exchanged.transactionId}/confirmation`, null, 500);

    await waitFor(() => {
      expect(screen.getByRole('alert').textContent).toContain('Rozhodnutí se nepodařilo vrátit.');
    });
  });
});
