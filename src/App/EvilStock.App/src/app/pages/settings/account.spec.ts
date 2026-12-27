import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { Session } from '../../auth/session';
import { SignOut } from '../../auth/sign-out';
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

  it.each([
    { status: 503, message: 'Odhlášení se nepodařilo dokončit' },
    { status: 401, message: 'ostatní zařízení mohou být dál přihlášená' },
  ])('signs out of every device only once confirmed and reports a $status', async ({ status, message }) => {
    const controller = await setup();
    const user = userEvent.setup();
    const everywhere = { method: 'POST', url: '/api/auth/logout-everywhere' };

    await user.click(screen.getByRole('button', { name: 'Odhlásit všechna zařízení' }));
    controller.expectNone(everywhere);
    const dialog = screen.getByRole('dialog', { name: 'Odhlásit všechna zařízení?' });
    await user.click(within(dialog).getByRole('button', { name: 'Odhlásit všude' }));
    const failed = await waitFor(() => controller.expectOne(everywhere));
    failed.flush(null, { status, statusText: String(status) });

    expect((await within(dialog).findByRole('alert')).textContent).toContain(message);
  });

  it('clears the failure of an earlier sign-out when signing out of every device', async () => {
    const controller = await setup();
    const user = userEvent.setup();
    const signOut = TestBed.inject(SignOut);
    signOut.failed.set(true);

    await user.click(screen.getByRole('button', { name: 'Odhlásit všechna zařízení' }));
    await user.click(screen.getByRole('button', { name: 'Odhlásit všude' }));
    (await waitFor(() => controller.expectOne('/api/auth/logout-everywhere'))).flush(null, {
      status: 503,
      statusText: '503',
    });

    expect(signOut.failed()).toBe(false);
  });

  it('goes on to the sign-in page when the session ended before the sign-out from every device', async () => {
    const controller = await setup();
    const user = userEvent.setup();
    const expired = vi.spyOn(TestBed.inject(Session), 'expired');

    await user.click(screen.getByRole('button', { name: 'Odhlásit všechna zařízení' }));
    await user.click(screen.getByRole('button', { name: 'Odhlásit všude' }));
    const refused = await waitFor(() => controller.expectOne('/api/auth/logout-everywhere'));
    refused.flush(null, { status: 401, statusText: '401' });
    await user.click(await screen.findByRole('button', { name: 'Přihlásit se' }));

    expect(expired).toHaveBeenCalled();
  });
});
