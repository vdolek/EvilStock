import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { GreetingsService } from '../api/generated';
import { authInterceptor } from './auth.interceptor';
import { Session } from './session';

@Component({ template: '' })
class Blank {}

const user = { email: 'jmeno@example.com', accessTokenExpires: '2026-12-08T10:15:00Z' };

function setup() {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([authInterceptor])),
      provideHttpClientTesting(),
      provideRouter([{ path: '**', component: Blank }]),
    ],
  });
  return { greetings: TestBed.inject(GreetingsService), controller: TestBed.inject(HttpTestingController) };
}

function flush(controller: HttpTestingController, url: string, status: number, body: object | null = null) {
  controller.expectOne(url).flush(body, { status, statusText: String(status) });
}

describe('authInterceptor', () => {
  it('refreshes an expired session once and repeats the request', async () => {
    const { greetings, controller } = setup();
    const result = firstValueFrom(greetings.listGreetings());

    flush(controller, '/api/greetings', 401);
    flush(controller, '/api/auth/refresh', 200, user);
    flush(controller, '/api/greetings', 200, []);

    expect(await result).toEqual([]);
    expect(TestBed.inject(Session).user()).toEqual(user);
    controller.verify();
  });

  it('shares one refresh among requests that fail together', async () => {
    const { greetings, controller } = setup();
    const results = Promise.all([
      firstValueFrom(greetings.listGreetings()),
      firstValueFrom(greetings.createGreeting({ text: 'Ahoj' })),
    ]);

    controller.match('/api/greetings').forEach((request) => {
      request.flush(null, { status: 401, statusText: '401' });
    });
    flush(controller, '/api/auth/refresh', 200, user);
    const [list, create] = controller.match('/api/greetings');
    list.flush([]);
    create.flush({ text: 'Ahoj' });

    expect(await results).toEqual([[], { text: 'Ahoj' }]);
    controller.verify();
  });

  it('repeats the request when another tab rotated the session first', async () => {
    const { greetings, controller } = setup();
    const result = firstValueFrom(greetings.listGreetings());

    flush(controller, '/api/greetings', 401);
    flush(controller, '/api/auth/refresh', 409);
    flush(controller, '/api/greetings', 200, []);

    expect(await result).toEqual([]);
    controller.verify();
  });

  it('refreshes again when the cookie of the tab that won the refresh had not arrived yet', async () => {
    const { greetings, controller } = setup();
    const result = firstValueFrom(greetings.listGreetings());

    flush(controller, '/api/greetings', 401);
    flush(controller, '/api/auth/refresh', 409);
    flush(controller, '/api/greetings', 401);
    flush(controller, '/api/auth/refresh', 200, user);
    flush(controller, '/api/greetings', 200, []);

    expect(await result).toEqual([]);
    controller.verify();
  });

  it('gives up when the repeated request is refused after a refresh', async () => {
    const { greetings, controller } = setup();
    const result = firstValueFrom(greetings.listGreetings());

    flush(controller, '/api/greetings', 401);
    flush(controller, '/api/auth/refresh', 200, user);
    flush(controller, '/api/greetings', 401);

    await expect(result).rejects.toMatchObject({ status: 401 });
    expect(TestBed.inject(Session).user()).toBeNull();
    controller.verify();
  });

  it('opens the sign-in page with the way back when the session ended', async () => {
    const { greetings, controller } = setup();
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/settings');
    const session = TestBed.inject(Session);
    const signedIn = session.check();
    flush(controller, '/api/auth/me', 200, user);
    await signedIn;

    const result = firstValueFrom(greetings.listGreetings());
    flush(controller, '/api/greetings', 401);
    flush(controller, '/api/auth/refresh', 401);

    await expect(result).rejects.toMatchObject({ status: 401 });
    expect(session.user()).toBeNull();
    await vi.waitFor(() => {
      expect(router.url).toBe('/login?return=%2Fsettings');
    });
    controller.verify();
  });
});
