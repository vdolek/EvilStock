import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { PriceDownloadItem } from '../../api/generated/model';
import { respond, state } from './fixtures';
import { PriceSources } from './price-sources';

async function setup() {
  const downloaded = vi.fn();
  await render(PriceSources, {
    on: { downloaded },
    providers: [provideHttpClient(), provideHttpClientTesting()],
  });
  await respond('GET', '/api/price-downloads', state);
  await waitFor(() => {
    expect(screen.queryByText(/^Načítám/)).toBeNull();
  });
  return downloaded;
}

describe('PriceSources', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('downloads prices and reloads the state', async () => {
    const downloaded = await setup();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout teď' }));
    await respond('POST', '/api/price-downloads', { skipped: false, sources: [] } satisfies PriceDownloadItem);
    await respond('GET', '/api/price-downloads', state);

    expect(screen.queryByText(/Právě běží jiné stažení/)).toBeNull();
    expect(downloaded).toHaveBeenCalledOnce();
  });

  it('says so when another download is running', async () => {
    await setup();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout teď' }));
    await respond('POST', '/api/price-downloads', { skipped: true, sources: [] } satisfies PriceDownloadItem);
    await respond('GET', '/api/price-downloads', state);

    expect(await screen.findByText(/Právě běží jiné stažení/)).toBeTruthy();
  });

  it('names the limit when the server refuses for too many downloads', async () => {
    await setup();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout teď' }));
    const request = await waitFor(() =>
      TestBed.inject(HttpTestingController).expectOne({ method: 'POST', url: '/api/price-downloads' }),
    );
    request.flush(null, { status: 429, statusText: 'Too Many Requests' });

    expect(await screen.findByText(/nejvýš pětkrát za 10 minut/)).toBeTruthy();
  });
});
