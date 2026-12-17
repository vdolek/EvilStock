import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { respond, respondAll, state, wallet, walletNone, runsPage, runsUrl } from './fixtures';
import { Trezor } from './trezor';

describe('Trezor', () => {
  it('renders', async () => {
    await render(Trezor, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    await respondAll('/api/accounts', [wallet]);
    await respond('GET', '/api/wallet-downloads', walletNone);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', runsUrl(['Trezor', 'AnyCoin', 'Blockchain'], true), runsPage([]));

    expect(screen.getByRole('heading', { level: 1, name: 'Trezor' })).toBeTruthy();
  });
});
