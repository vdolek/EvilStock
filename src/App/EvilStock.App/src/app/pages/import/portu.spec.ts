import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { chooseFile, classic, imported, respond, respondAll, state, runsPage, runsUrl } from './fixtures';
import { Portu } from './portu';

async function setup() {
  await render(Portu, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  await respondAll('/api/accounts', [classic]);
  await respond('GET', '/api/price-downloads', state);
  await respond('GET', runsUrl(['Portu']), runsPage([]));
}

describe('Portu', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('renders', async () => {
    await setup();

    expect(screen.getByRole('heading', { level: 1, name: 'Portu' })).toBeTruthy();
    expect(await screen.findByText('Zatím žádný běh.')).toBeTruthy();
  });

  it('reloads the runs and the accounts after an upload and follows the price download it started', async () => {
    await setup();
    await chooseFile();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Nahrát' }));
    await respond('POST', `/api/accounts/${classic.id}/portu-imports`, imported, 201);
    await respond('GET', runsUrl(['Portu']), runsPage([]));
    await respondAll('/api/accounts', [
      { ...classic, portfolios: [{ id: '0193a000-0000-7000-8000-000000000101', name: 'Akcie' }] },
    ]);
    await respond('GET', '/api/price-downloads', { ...state, pending: true });

    expect(await screen.findByText('1 portfolio')).toBeTruthy();

    expect(await screen.findByRole('link', { name: /Stahuji ceny nových transakcí/ })).toBeTruthy();

    const controller = TestBed.inject(HttpTestingController);
    const poll = await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/price-downloads' }), {
      timeout: 4000,
    });
    poll.flush(state);

    expect(await screen.findByRole('link', { name: 'Ceny stažené' })).toBeTruthy();
    expect(screen.queryByRole('link', { name: /Stahuji ceny/ })).toBeNull();
  }, 10_000);
});
