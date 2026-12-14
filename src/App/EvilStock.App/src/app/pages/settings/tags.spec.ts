import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, TagItem } from '../../api/generated/model';
import { Tags } from './tags';

const portu: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [
    { id: '0193a000-0000-7000-8000-000000000011', name: 'Akciové' },
    { id: '0193a000-0000-7000-8000-000000000012', name: 'Dluhopisové' },
  ],
};

const shares: TagItem = {
  id: '0193a000-0000-7000-8000-000000000101',
  name: 'Akcie',
  portfolioIds: [portu.portfolios[0].id],
};

let http: HttpTestingController | undefined;

async function setup(tags: TagItem[] = [shares]) {
  await render(Tags, { providers: [provideHttpClient(), provideHttpClientTesting()] });
  http = TestBed.inject(HttpTestingController);
  const controller = http;
  (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/tags' }))).flush(tags);
  (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/accounts' }))).flush([portu]);
  return controller;
}

async function reloadTags(controller: HttpTestingController, tags: TagItem[]) {
  (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/tags' }))).flush(tags);
}

describe('Tags', () => {
  afterEach(() => {
    http?.verify();
    http = undefined;
  });

  it('lists a tag with the names of its portfolios', async () => {
    await setup();

    const list = screen.getByRole('list', { name: 'Štítky' });
    expect(await within(list).findByText('1 portfolio: Akciové')).toBeTruthy();
  });

  it('creates a tag and reports a duplicate name at its field', async () => {
    const controller = await setup([]);
    const user = userEvent.setup();

    await user.type(screen.getByLabelText(/^Nový štítek/), 'Akcie');
    await user.click(screen.getByRole('button', { name: 'Přidat štítek' }));
    const request = await waitFor(() => controller.expectOne({ method: 'POST', url: '/api/tags' }));
    request.flush({}, { status: 409, statusText: 'Conflict' });

    expect(request.request.body).toEqual({ name: 'Akcie' });
    expect(await screen.findByText('Štítek s tímto názvem už existuje.')).toBeTruthy();
  });

  it('saves the portfolios checked in the tree', async () => {
    const controller = await setup();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Portfolia štítku Akcie' }));
    const panel = screen.getByRole('group', { name: 'Portfolia se štítkem Akcie' });
    await user.click(within(panel).getByRole('checkbox', { name: 'Dluhopisové' }));
    await user.click(within(panel).getByRole('button', { name: 'Uložit' }));
    const request = await waitFor(() =>
      controller.expectOne({ method: 'PUT', url: `/api/tags/${shares.id}/portfolios` }),
    );
    request.flush({ ...shares, portfolioIds: portu.portfolios.map((portfolio) => portfolio.id) });
    await reloadTags(controller, [{ ...shares, portfolioIds: portu.portfolios.map((portfolio) => portfolio.id) }]);

    expect(request.request.body).toEqual({ portfolioIds: portu.portfolios.map((portfolio) => portfolio.id) });
    expect(await screen.findByText('2 portfolia: Akciové, Dluhopisové')).toBeTruthy();
    expect(screen.queryByRole('group', { name: 'Portfolia se štítkem Akcie' })).toBeNull();
  });

  it('saves no portfolios before the accounts load', async () => {
    await render(Tags, { providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    const controller = http;
    (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/tags' }))).flush([shares]);

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Portfolia štítku Akcie' }));

    const panel = screen.getByRole('group', { name: 'Portfolia se štítkem Akcie' });
    expect(within(panel).getByRole('button', { name: 'Uložit' })).toHaveProperty('disabled', true);
    controller.expectOne({ method: 'GET', url: '/api/accounts' }).flush([portu]);
  });
});
