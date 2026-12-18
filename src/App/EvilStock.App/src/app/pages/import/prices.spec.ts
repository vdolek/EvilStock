import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { respond, state, runsPage, runsUrl } from './fixtures';
import { Prices } from './prices';

describe('Prices', () => {
  it('renders', async () => {
    await render(Prices, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', runsUrl(['Cnb', 'Csu', 'Yahoo'], true), runsPage([]));

    expect(screen.getByRole('heading', { level: 1, name: 'Ceny a kurzy' })).toBeTruthy();
  });
});
