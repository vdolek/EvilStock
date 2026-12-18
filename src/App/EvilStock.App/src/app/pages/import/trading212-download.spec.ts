import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { Trading212DownloadStateItem } from '../../api/generated/model';
import { respond, respondAll, trading212Off, trading212On, trading212Run } from './fixtures';
import { Trading212Download } from './trading212-download';

async function setup(state: Trading212DownloadStateItem) {
  const downloaded = vi.fn();
  await render(Trading212Download, {
    on: { downloaded },
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  await respond('GET', '/api/trading212-downloads', state);
  await respondAll('/api/accounts', []);
  await waitFor(() => {
    expect(screen.queryByText(/^Načítám/)).toBeNull();
  });
  return downloaded;
}

describe('Trading212Download', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('says where the key is set and offers no download without it', async () => {
    await setup(trading212Off);

    const card = screen.getByRole('region', { name: 'Stažení účtu' });
    expect(within(card).getByRole('link', { name: 'Nastavit v Připojení' }).getAttribute('href')).toBe(
      '/settings/connections',
    );
    expect(within(card).queryByRole('button', { name: 'Stáhnout teď' })).toBeNull();
  });

  it('asks for a download and follows it until a newer run', async () => {
    const downloaded = await setup(trading212On);
    const card = screen.getByRole('region', { name: 'Stažení účtu' });

    await userEvent.setup().click(within(card).getByRole('button', { name: 'Stáhnout teď' }));
    await respond('POST', '/api/trading212-downloads', null, 202);
    // Another instance may have taken the request; the card waits for a newer run.
    await respond('GET', '/api/trading212-downloads', trading212On);

    expect(await within(card).findByText(/Stahuji účet Trading 212/)).toBeTruthy();

    const controller = TestBed.inject(HttpTestingController);
    const poll = await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/trading212-downloads' }), {
      timeout: 4000,
    });
    poll.flush({ ...trading212On, lastRun: { ...trading212Run, id: '0193a000-0000-7000-8000-000000000021' } });

    await waitFor(() => {
      expect(within(card).queryByText(/Stahuji účet Trading 212/)).toBeNull();
    });
    expect(downloaded).toHaveBeenCalledOnce();
  }, 10_000);
});
