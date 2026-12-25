import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { Session } from '../auth/session';
import { amountScale } from '../ui/private/amount-scale';
import { PrivateMode } from '../ui/private/private-mode';
import { InvestmentLinks } from '../investments/investment-links';
import { Layout } from './layout';

@Component({ template: '' })
class Blank {}

let pageLoads = 0;

const user = { email: 'jmeno@example.com', accessTokenExpires: '2026-12-08T10:15:00Z' };

async function setup() {
  await render(Layout, {
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([
        { path: 'import/portu', component: Blank, data: { back: '/import', heading: 'Portu' } },
        { path: 'projection', component: Blank, data: { back: '/analyses', heading: 'Projekce' } },
        { path: 'transactions', component: Blank, data: { named: 'Transakce' } },
        { path: 'portfolios/:id', component: Blank, data: { back: '/', investment: true, named: 'portfolio' } },
        { path: 'assets/:key', component: Blank, data: { back: '/', investment: true, named: 'aktivum' } },
        {
          path: 'offline',
          loadComponent: () =>
            ++pageLoads === 1
              ? Promise.reject(new TypeError('Failed to fetch dynamically imported module'))
              : Promise.resolve(Blank),
        },
        { path: '**', component: Blank, data: { notFound: true } },
      ]),
    ],
  });
  const controller = TestBed.inject(HttpTestingController);
  const session = TestBed.inject(Session);
  const checked = session.check();
  controller.expectOne('/api/auth/me').flush(user);
  await checked;
  return { controller, session };
}

async function signOut(controller: HttpTestingController, status: number) {
  await userEvent.setup().click(await screen.findByRole('button', { name: 'Odhlásit' }));
  const request = await waitFor(() => controller.expectOne({ method: 'POST', url: '/api/auth/logout' }));
  request.flush(null, { status, statusText: String(status) });
}

describe('Layout', () => {
  afterEach(() => {
    localStorage.clear();
    amountScale.set(1);
  });

  it('opens the commit of the build from the version, in a dialog outside the panel a narrow window hides', async () => {
    const { controller } = await setup();
    controller.expectOne('/version').flush({
      version: '1.2.3',
      commit: '0123456789abcdef0123456789abcdef01234567',
      committedAt: '2026-12-08T10:15:00Z',
      builtAt: '2026-12-08T10:20:00Z',
    });

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Verze 1.2.3' }));

    const dialog = await screen.findByRole('dialog', { name: 'O aplikaci' });
    expect(within(dialog).getByText('0123456')).toBeTruthy();
    expect(dialog.closest('app-panel')).toBeNull();
  });

  it('signs out and opens the sign-in page', async () => {
    const { controller, session } = await setup();

    await signOut(controller, 204);

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/login');
    });
    expect(session.user()).toBeNull();
  });

  it('leads the top bar of a subpage back to the page above it', async () => {
    await setup();

    expect(screen.queryByRole('link', { name: 'Zpět', hidden: true })).toBeNull();
    // The top bar shows on mobile only.
    await TestBed.inject(Router).navigateByUrl('/import/portu');

    expect((await screen.findByRole('link', { name: 'Zpět', hidden: true })).getAttribute('href')).toBe('/import');
  });

  it("leads the back arrow of a detail to the page the user came from with the detail's period", async () => {
    await setup();
    const router = TestBed.inject(Router);
    const links = TestBed.inject(InvestmentLinks);
    const back = async () =>
      (await screen.findByRole('link', { name: /^Zpět/, hidden: true })).getAttribute('aria-label');
    const href = () => screen.getByRole('link', { name: /^Zpět/, hidden: true }).getAttribute('href');

    await router.navigateByUrl('/assets/a');
    expect(await back()).toBe('Zpět na Přehled');

    await router.navigateByUrl('/transactions?kind=buys&period=year');
    await router.navigateByUrl('/portfolios/p?period=year');
    links.params.set({ period: 'month' });
    await router.navigateByUrl('/portfolios/p?period=month');
    expect(await back()).toBe('Zpět na Transakce');
    expect(href()).toBe('/transactions?kind=buys&period=month');

    await router.navigateByUrl('/assets/a?period=month');
    expect(await back()).toBe('Zpět na portfolio');
    await router.navigateByUrl('/portfolios/p?period=month');
    expect(await back()).toBe('Zpět na Transakce');
  });

  it('marks Analýzy of the mobile bar on an analysis', async () => {
    await setup();
    const analyses = screen.getByRole('link', { name: 'Analýzy', hidden: true });
    expect(analyses.getAttribute('aria-current')).toBeNull();

    await TestBed.inject(Router).navigateByUrl('/projection');

    await waitFor(() => {
      expect(analyses.getAttribute('aria-current')).toBe('page');
    });
  });

  it('keeps Přehled of the mobile bar active on a detail opened from it and on a missing page', async () => {
    await setup();
    const router = TestBed.inject(Router);
    const tabs = document.querySelector('nav.tabs');
    if (!(tabs instanceof HTMLElement)) throw new Error('The mobile bar is missing.');
    const bar = within(tabs);
    const overview = bar.getByRole('link', { name: 'Přehled', hidden: true });
    const transactions = bar.getByRole('link', { name: 'Transakce', hidden: true });

    await router.navigateByUrl('/transactions');
    await router.navigateByUrl('/assets/a');
    await waitFor(() => {
      expect(transactions.getAttribute('aria-current')).toBe('page');
    });
    expect(overview.getAttribute('aria-current')).toBeNull();

    await router.navigateByUrl('/neexistuje');
    await waitFor(() => {
      expect(overview.getAttribute('aria-current')).toBe('page');
    });
    expect(transactions.getAttribute('aria-current')).toBeNull();
  });

  it('marks Import of the mobile bar with the worst source state, else the transfers left to pair', async () => {
    const { controller } = await setup();

    controller.expectOne('/api/source-statuses').flush([]);
    controller.expectOne((request) => request.url === '/api/transfers/unpaired').flush({ items: [], total: 3 });

    expect(await screen.findByRole('img', { name: '3 nespárované přesuny', hidden: true })).toBeTruthy();
  });

  it('warns of an environment other than production in the panel and in the top bar', async () => {
    const { controller } = await setup();

    controller.expectOne('/api/environment').flush({ name: 'Staging', isProduction: false });

    expect(await screen.findAllByText('Staging')).toHaveLength(2);
  });

  it('stays signed in and says so when the sign-out fails', async () => {
    const { controller, session } = await setup();

    await signOut(controller, 503);

    expect((await screen.findByRole('alert')).textContent).toContain('zůstáváte přihlášeni');
    expect(session.user()).toEqual(user);
  });

  it('marks the sample amounts on every page and turns them off', async () => {
    await setup();
    const privateMode = TestBed.inject(PrivateMode);
    privateMode.choose('sample');

    expect((await screen.findByText('Ukázkové částky.')).closest('app-alert')).toBeTruthy();
    await userEvent.setup().click(screen.getByRole('button', { name: 'Vypnout' }));

    expect(privateMode.mode()).toBe('off');
    expect(screen.queryByText('Ukázkové částky.')).toBeNull();
  });

  it('says a page did not load and loads it again on request', async () => {
    await setup();
    const router = TestBed.inject(Router);
    pageLoads = 0;

    await router.navigateByUrl('/offline').catch(() => false);

    expect((await screen.findByRole('alert')).textContent).toContain('Stránka se nenačetla');
    await userEvent.setup().click(screen.getByRole('button', { name: 'Zkusit znovu' }));

    await waitFor(() => {
      expect(router.url).toBe('/offline');
    });
    expect(screen.queryByRole('alert')).toBeNull();
  });
});
