import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { crypto, respond, respondAll, state, runsPage, runsUrl } from './fixtures';
import { Revolut } from './revolut';

describe('Revolut', () => {
  it('renders', async () => {
    await render(Revolut, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    await respondAll('/api/accounts', [crypto]);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', runsUrl(['Revolut']), runsPage([]));

    expect(screen.getByRole('heading', { level: 1, name: 'Revolut' })).toBeTruthy();
  });
});
