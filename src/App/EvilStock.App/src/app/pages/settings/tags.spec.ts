import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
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

async function setup(tags: TagItem[] = [shares], accounts: AccountItem[] = [portu]) {
  await render(Tags, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  http = TestBed.inject(HttpTestingController);
  const controller = http;
  (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/tags' }))).flush(tags);
  (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/accounts' }))).flush(accounts);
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

  it('lists a tag with its portfolios and the portfolios without a tag', async () => {
    await setup();

    const table = screen.getByRole('table', { name: 'Štítky' });
    expect(screen.getByRole('heading', { level: 1, name: 'Štítky' })).toBeTruthy();
    expect(within(table).getByRole('rowheader', { name: 'Akcie' })).toBeTruthy();
    expect(await within(table).findByText('Akciové')).toBeTruthy();
    expect(screen.getByText('Bez štítku zůstává 1 portfolio: Dluhopisové.')).toBeTruthy();
  });

  it('names the only portfolio of an account by the account', async () => {
    const dip: AccountItem = {
      id: '0193a000-0000-7000-8000-000000000002',
      platform: 'Portu',
      name: 'DIP',
      portfolios: [{ id: '0193a000-0000-7000-8000-000000000021', name: 'Penzijní' }],
    };
    await setup([{ ...shares, portfolioIds: [...shares.portfolioIds, dip.portfolios[0].id] }], [portu, dip]);

    const table = screen.getByRole('table', { name: 'Štítky' });
    expect(await within(table).findByText(/DIP/)).toBeTruthy();
    expect(within(table).queryByText(/Penzijní/)).toBeNull();
  });

  it('creates a tag with its portfolios and reports a duplicate name at its field', async () => {
    const controller = await setup([]);
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Nový štítek' }));
    const dialog = screen.getByRole('dialog', { name: 'Nový štítek' });
    await user.type(within(dialog).getByLabelText(/^Název/), 'Akcie');
    await user.click(within(dialog).getByRole('checkbox', { name: 'Akciové' }));
    await user.click(within(dialog).getByRole('button', { name: 'Uložit' }));
    const refused = await waitFor(() => controller.expectOne({ method: 'POST', url: '/api/tags' }));
    refused.flush({}, { status: 409, statusText: 'Conflict' });
    expect(await within(dialog).findByText('Štítek s tímto názvem už existuje.')).toBeTruthy();

    await user.clear(within(dialog).getByLabelText(/^Název/));
    await user.type(within(dialog).getByLabelText(/^Název/), 'Fondy');
    await user.click(within(dialog).getByRole('button', { name: 'Uložit' }));
    (await waitFor(() => controller.expectOne({ method: 'POST', url: '/api/tags' }))).flush({
      ...shares,
      name: 'Fondy',
      portfolioIds: [],
    });
    const portfolios = await waitFor(() =>
      controller.expectOne({ method: 'PUT', url: `/api/tags/${shares.id}/portfolios` }),
    );
    portfolios.flush(shares);
    await reloadTags(controller, [shares]);

    expect(portfolios.request.body).toEqual({ portfolioIds: [portu.portfolios[0].id] });
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    });
  });

  it('retries only the portfolios of a created tag after they failed to save', async () => {
    const controller = await setup([]);
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Nový štítek' }));
    const dialog = screen.getByRole('dialog', { name: 'Nový štítek' });
    await user.type(within(dialog).getByLabelText(/^Název/), 'Akcie');
    await user.click(within(dialog).getByRole('checkbox', { name: 'Akciové' }));
    await user.click(within(dialog).getByRole('button', { name: 'Uložit' }));
    (await waitFor(() => controller.expectOne({ method: 'POST', url: '/api/tags' }))).flush({
      ...shares,
      portfolioIds: [],
    });
    (await waitFor(() => controller.expectOne({ method: 'PUT', url: `/api/tags/${shares.id}/portfolios` }))).flush(
      {},
      { status: 500, statusText: 'Server Error' },
    );
    await reloadTags(controller, [{ ...shares, portfolioIds: [] }]);

    await user.click(within(dialog).getByRole('button', { name: 'Uložit' }));
    controller.expectNone({ method: 'POST', url: '/api/tags' }, 'a retry does not create the tag again');
    (await waitFor(() => controller.expectOne({ method: 'PUT', url: `/api/tags/${shares.id}/portfolios` }))).flush(
      shares,
    );
    await reloadTags(controller, [shares]);
    await waitFor(() => {
      expect(screen.queryByRole('dialog')).toBeNull();
    });
  });

  it('renames a tag and leaves its unchanged portfolios alone', async () => {
    const controller = await setup();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Upravit štítek Akcie' }));
    const dialog = screen.getByRole('dialog', { name: 'Upravit štítek' });
    await user.clear(within(dialog).getByLabelText(/^Název/));
    await user.type(within(dialog).getByLabelText(/^Název/), 'Akcie USA');
    await user.click(within(dialog).getByRole('button', { name: 'Uložit' }));
    const rename = await waitFor(() => controller.expectOne({ method: 'PUT', url: `/api/tags/${shares.id}` }));
    rename.flush({ ...shares, name: 'Akcie USA' });
    await reloadTags(controller, [{ ...shares, name: 'Akcie USA' }]);

    expect(rename.request.body).toEqual({ name: 'Akcie USA' });
  });

  it('deletes a tag once confirmed', async () => {
    const controller = await setup();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Smazat štítek Akcie' }));
    const dialog = screen.getByRole('dialog', { name: 'Smazat štítek?' });
    await user.click(within(dialog).getByRole('button', { name: 'Smazat štítek' }));
    (await waitFor(() => controller.expectOne({ method: 'DELETE', url: `/api/tags/${shares.id}` }))).flush(null);
    await reloadTags(controller, []);

    expect(await screen.findByText('Zatím žádný štítek.')).toBeTruthy();
  });

  it('saves no tag before the accounts load', async () => {
    await render(Tags, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    const controller = http;
    (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/tags' }))).flush([shares]);

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Upravit štítek Akcie' }));

    const dialog = screen.getByRole('dialog', { name: 'Upravit štítek' });
    expect(within(dialog).getByRole('button', { name: 'Uložit' })).toHaveProperty('disabled', true);
    controller.expectOne({ method: 'GET', url: '/api/accounts' }).flush([portu]);
  });
});
