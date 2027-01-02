import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { respond, state, trading212Off, runsPage, runsUrl } from './fixtures';
import { Trading212 } from './trading212';

describe('Trading212', () => {
  it('renders', async () => {
    await render(Trading212, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    await respond('GET', '/api/trading212-downloads', trading212Off);
    await respond('GET', '/api/price-downloads', state);
    await respond('GET', runsUrl(['Trading212'], true), runsPage([]));
    await respond('GET', '/api/trading212-events', { events: [] });

    expect(screen.getByRole('heading', { level: 1, name: 'Trading 212' })).toBeTruthy();
  });
});
