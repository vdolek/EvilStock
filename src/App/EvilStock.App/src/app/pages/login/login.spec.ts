import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { SignedInUser } from '../../api/generated/model';
import { Login } from './login';

@Component({ template: '' })
class Blank {}

const url = '/api/auth/login';
const user: SignedInUser = { email: 'jmeno@example.com', accessTokenExpires: '2026-12-08T10:15:00Z' };

let http: HttpTestingController | undefined;

async function setup(returnTo?: string) {
  await render(Login, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: '**', component: Blank }])],
    inputs: returnTo ? { return: returnTo } : {},
  });
  http = TestBed.inject(HttpTestingController);
  return http;
}

async function signIn(controller: HttpTestingController, status: number, body: SignedInUser | null = null) {
  const user = userEvent.setup();
  await user.type(screen.getByRole('textbox', { name: 'E-mail' }), 'jmeno@example.com');
  await user.type(screen.getByLabelText('Heslo'), 'spravne-heslo');
  await user.click(screen.getByRole('button', { name: 'Přihlásit se' }));

  const request = await waitFor(() => controller.expectOne({ method: 'POST', url }));
  request.flush(body, { status, statusText: String(status) });
  return request;
}

describe('Login', () => {
  afterEach(() => {
    http?.verify();
    http = undefined;
  });

  it('renders', async () => {
    await setup();

    expect(screen.getByRole('heading', { level: 1, name: 'Přihlášení' })).toBeTruthy();
  });

  it('sends nothing without the e-mail and the password', async () => {
    await setup();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Přihlásit se' }));

    expect(await screen.findByText('Zadejte e-mail.')).toBeTruthy();
    expect(screen.getByText('Zadejte heslo.')).toBeTruthy();
  });

  it('signs in and opens the page it was sent from', async () => {
    const controller = await setup('/settings');

    const request = await signIn(controller, 200, user);

    expect(request.request.body).toEqual({ email: 'jmeno@example.com', password: 'spravne-heslo' });
    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/settings');
    });
  });

  it('opens the home page instead of a return address outside the application', async () => {
    const controller = await setup('//evil.example/');

    await signIn(controller, 200, user);

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/');
    });
  });

  it('reports wrong credentials', async () => {
    const controller = await setup();

    await signIn(controller, 401);

    expect((await screen.findByRole('alert')).textContent).toContain('Nesprávný e-mail nebo heslo.');
  });

  it('reports a locked account', async () => {
    const controller = await setup();

    await signIn(controller, 423);

    expect((await screen.findByRole('alert')).textContent).toContain('dočasně zamčené');
  });
});
