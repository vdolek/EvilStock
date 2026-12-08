import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { Session } from '../auth/session';
import { Layout } from './layout';

@Component({ template: '' })
class Blank {}

const user = { email: 'jmeno@example.com', accessTokenExpires: '2026-12-08T10:15:00Z' };

async function setup() {
  await render(Layout, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: '**', component: Blank }])],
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
  it('signs out and opens the sign-in page', async () => {
    const { controller, session } = await setup();

    await signOut(controller, 204);

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/login');
    });
    expect(session.user()).toBeNull();
  });

  it('stays signed in and says so when the sign-out fails', async () => {
    const { controller, session } = await setup();

    await signOut(controller, 503);

    expect((await screen.findByRole('alert')).textContent).toContain('zůstáváte přihlášeni');
    expect(session.user()).toEqual(user);
  });
});
