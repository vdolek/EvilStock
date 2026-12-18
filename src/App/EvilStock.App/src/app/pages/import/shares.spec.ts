import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { respond, respondAll, state } from './fixtures';
import { Shares } from './shares';

describe('Shares', () => {
  it('renders', async () => {
    await render(Shares, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    await respondAll('/api/accounts', []);
    await respond('GET', '/api/price-downloads', state);

    expect(screen.getByRole('heading', { level: 1, name: 'Zaměstnanecké akcie' })).toBeTruthy();
  });
});
