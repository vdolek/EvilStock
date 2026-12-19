import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { WalletDownloadStateItem } from '../../api/generated/model';
import { respond, respondAll, walletNone, walletRun } from './fixtures';
import { WalletDownload } from './wallet-download';

async function setup(state: WalletDownloadStateItem) {
  await render(WalletDownload, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  await respond('GET', '/api/wallet-downloads', state);
  await respondAll('/api/accounts', []);
  await waitFor(() => {
    expect(screen.queryByText(/^Načítám/)).toBeNull();
  });
}

describe('WalletDownload', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('sends to the settings while no wallet address is entered', async () => {
    await setup(walletNone);

    const card = screen.getByRole('region', { name: 'Trezor' });
    expect(within(card).getByRole('link', { name: 'Zadat adresy v Nastavení' }).getAttribute('href')).toBe(
      '/settings/wallet-addresses',
    );
    expect(within(card).queryByRole('button', { name: 'Stáhnout teď' })).toBeNull();
  });

  it('shows the note of the last download and offers its other warnings', async () => {
    await setup({
      addresses: 6,
      networks: 5,
      lastRun: walletRun,
      nextDownload: '2026-12-09T11:00:00Z',
      running: false,
    });

    const card = screen.getByRole('region', { name: 'Trezor' });
    await userEvent.setup().click(within(card).getByRole('button', { name: 'a 1 další' }));
    const warnings = await screen.findByRole('list', { name: 'Varování' });
    expect(
      within(warnings)
        .getAllByRole('listitem')
        .map((item) => item.textContent.trim()),
    ).toEqual(walletRun.warnings);
    expect(within(card).getByText('6 adres v 5 sítích')).toBeTruthy();
  });

  it('offers a retry when the state does not load', async () => {
    await render(WalletDownload, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    const request = await waitFor(() => TestBed.inject(HttpTestingController).expectOne('/api/wallet-downloads'));
    request.flush(null, { status: 500, statusText: 'Server Error' });
    await respondAll('/api/accounts', []);

    expect(await screen.findByText(/Stav Trezoru se nepodařilo načíst/)).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Zkusit znovu' })).toBeTruthy();
  });
});
