import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { GreetingItem } from '../../api/generated/model';
import { Hello } from './hello';

const url = '/api/greetings';

const morning: GreetingItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  text: 'Dobré ráno',
  created: '2026-12-07T08:00:00Z',
};

const evening: GreetingItem = {
  id: '0193a000-0000-7000-8000-000000000002',
  text: 'Dobrý večer',
  created: '2026-12-07T20:00:00Z',
};

let http: HttpTestingController | undefined;

async function setup(initial: GreetingItem[]) {
  await render(Hello, { providers: [provideHttpClient(), provideHttpClientTesting()] });
  const controller = TestBed.inject(HttpTestingController);
  http = controller;
  await respond(controller, 'GET', initial);
  return controller;
}

async function respond(
  controller: HttpTestingController,
  method: string,
  body: GreetingItem | GreetingItem[],
  status = 200,
) {
  const request = await waitFor(() => controller.expectOne({ method, url }));
  request.flush(body, { status, statusText: String(status) });
  return request;
}

const greetingList = () => screen.findByRole('list', { name: 'Seznam' });

describe('Hello', () => {
  afterEach(() => {
    http?.verify();
    http = undefined;
  });

  it('renders', async () => {
    await setup([]);

    expect(screen.getByRole('heading', { level: 1, name: 'Pozdravy' })).toBeTruthy();
  });

  it('shows the empty state when there is no greeting', async () => {
    await setup([]);

    expect(await screen.findByText('Zatím tu není žádný pozdrav.')).toBeTruthy();
    expect(screen.queryByRole('list', { name: 'Seznam' })).toBeNull();
  });

  it('lists the greetings in the order the API returns them', async () => {
    await setup([evening, morning]);

    const items = within(await greetingList()).getAllByRole('listitem');
    expect(items.map((item) => item.querySelector('.text')?.textContent)).toEqual(['Dobrý večer', 'Dobré ráno']);
  });

  it('saves a greeting and reloads the list', async () => {
    const controller = await setup([morning]);
    const user = userEvent.setup();
    const input = await screen.findByRole<HTMLInputElement>('textbox', { name: 'Nový pozdrav' });

    await user.type(input, 'Dobrý večer');
    await user.click(screen.getByRole('button', { name: 'Přidat' }));

    const create = await respond(controller, 'POST', evening, 201);
    expect(create.request.body).toEqual({ text: 'Dobrý večer' });
    await respond(controller, 'GET', [evening, morning]);

    expect(await within(await greetingList()).findByText('Dobrý večer')).toBeTruthy();
    expect(input.value).toBe('');
  });

  it('shows a validation error and sends nothing for a blank greeting', async () => {
    await setup([]);
    const user = userEvent.setup();

    await user.type(await screen.findByRole('textbox', { name: 'Nový pozdrav' }), '   ');
    await user.click(screen.getByRole('button', { name: 'Přidat' }));

    expect(await screen.findByText('Pozdrav nesmí obsahovat jen mezery.')).toBeTruthy();
  });
});
