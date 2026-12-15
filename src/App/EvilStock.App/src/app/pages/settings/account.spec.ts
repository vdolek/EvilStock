import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { Account } from './account';

const url = '/api/auth/password';

let http: HttpTestingController | undefined;

async function setup() {
  await render(Account, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  http = TestBed.inject(HttpTestingController);
  return http;
}

async function change(current: string, fresh: string, repeated = fresh) {
  const user = userEvent.setup();
  await user.type(screen.getByLabelText(/^Současné heslo/), current);
  await user.type(screen.getByLabelText(/^Nové heslo\b(?! znovu)/), fresh);
  await user.type(screen.getByLabelText(/^Nové heslo znovu/), repeated);
  await user.click(screen.getByRole('button', { name: 'Změnit heslo' }));
}

async function respond(controller: HttpTestingController, status: number, body: object | null = null) {
  const request = await waitFor(() => controller.expectOne({ method: 'PUT', url }));
  request.flush(body, { status, statusText: String(status) });
  return request;
}

describe('Account', () => {
  afterEach(() => {
    http?.verify();
    http = undefined;
  });

  it('renders', async () => {
    await setup();

    expect(screen.getByRole('heading', { level: 1, name: 'Účet' })).toBeTruthy();
  });

  it('sends nothing when the repeated password differs', async () => {
    await setup();

    await change('soucasne-heslo', 'nove-heslo-1234', 'nove-heslo-9999');

    expect(await screen.findByText('Hesla se neshodují.')).toBeTruthy();
  });

  it('sends nothing for a new password shorter than 12 characters', async () => {
    await setup();

    await change('soucasne-heslo', 'kratke');

    expect(await screen.findByText('Nové heslo musí mít aspoň 12 znaků.')).toBeTruthy();
  });

  it('changes the password, reports it and empties the form', async () => {
    const controller = await setup();

    await change('soucasne-heslo', 'nove-heslo-1234');
    const request = await respond(controller, 204);

    expect(request.request.body).toEqual({ currentPassword: 'soucasne-heslo', newPassword: 'nove-heslo-1234' });
    expect((await screen.findByRole('status')).textContent).toContain('Heslo je změněné.');
    expect(screen.getByLabelText<HTMLInputElement>(/^Současné heslo/).value).toBe('');
  });

  it('shows a wrong current password at its field', async () => {
    const controller = await setup();

    await change('spatne-heslo', 'nove-heslo-1234');
    await respond(controller, 400, { errors: { CurrentPassword: ['The current password does not match.'] } });

    expect(await screen.findByText('Současné heslo nesouhlasí.')).toBeTruthy();
    expect(screen.getByLabelText(/^Současné heslo/).getAttribute('aria-invalid')).toBe('true');
  });

  it('reports a locked account', async () => {
    const controller = await setup();

    await change('spatne-heslo', 'nove-heslo-1234');
    await respond(controller, 423);

    expect((await screen.findByRole('alert')).textContent).toContain('dočasně zamčené');
  });
});
