import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { respond, state, wallet, walletNone } from './fixtures';
import { Trezor } from './trezor';

describe('Trezor', () => {
  it('renders', async () => {
    await render(Trezor, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    await respond('GET', '/api/accounts', [wallet]);
    await respond('GET', '/api/wallet-downloads', walletNone);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', '/api/import-runs?source=Trezor&source=AnyCoin&source=Blockchain', []);

    expect(screen.getByRole('heading', { level: 1, name: 'Trezor' })).toBeTruthy();
  });
});
