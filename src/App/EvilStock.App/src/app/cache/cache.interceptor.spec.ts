import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef, Component } from '@angular/core';
import { StocksService, TagsService, listAccountsResource } from '../api/generated';
import { freshRead } from './api-cache';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { authInterceptor } from '../auth/auth.interceptor';
import { Session } from '../auth/session';
import { cacheInterceptor } from './cache.interceptor';

@Component({ template: '' })
class Blank {}

function setup() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(withInterceptors([cacheInterceptor])), provideHttpClientTesting()],
  });
  return { tags: TestBed.inject(TagsService), controller: TestBed.inject(HttpTestingController) };
}

function setupWithSession() {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([cacheInterceptor, authInterceptor])),
      provideHttpClientTesting(),
      provideRouter([{ path: '**', component: Blank }]),
    ],
  });
  return {
    tags: TestBed.inject(TagsService),
    session: TestBed.inject(Session),
    controller: TestBed.inject(HttpTestingController),
  };
}

function read(tags: TagsService): unknown[] {
  const bodies: unknown[] = [];
  tags.listTags().subscribe((body) => {
    bodies.push(body);
  });
  return bodies;
}

describe('cacheInterceptor', () => {
  it('shows the last response of a read at once and then the fresh one', async () => {
    const { controller } = setup();
    const accounts = TestBed.runInInjectionContext(() => listAccountsResource());
    const stable = () => TestBed.inject(ApplicationRef).whenStable();

    TestBed.tick();
    controller.expectOne('/api/accounts').flush([{ name: 'Invest' }]);
    await stable();
    accounts.reload();
    TestBed.tick();
    await stable();

    expect(accounts.isLoading()).toBe(false);
    expect(accounts.value()).toEqual([{ name: 'Invest' }]);

    controller.expectOne('/api/accounts').flush([{ name: 'Spoření' }]);
    await stable();

    expect(accounts.value()).toEqual([{ name: 'Spoření' }]);
  });

  it('leaves out a fresh response the same as the last one', () => {
    const { tags, controller } = setup();

    read(tags);
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    const bodies = read(tags);

    expect(bodies).toEqual([[{ name: 'Penze' }]]);
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    expect(bodies).toEqual([[{ name: 'Penze' }]]);
  });

  it('forgets every response on a write', () => {
    const { tags, controller } = setup();

    read(tags);
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    tags.createTag({ name: 'Děti' }).subscribe();
    controller.expectOne({ method: 'POST', url: '/api/tags' }).flush({});
    const bodies = read(tags);

    expect(bodies).toEqual([]);
    controller.expectOne('/api/tags').flush([{ name: 'Děti' }, { name: 'Penze' }]);
    expect(bodies).toEqual([[{ name: 'Děti' }, { name: 'Penze' }]]);
  });

  it('does not store a read answered after a write', () => {
    const { tags, controller } = setup();

    read(tags);
    tags.createTag({ name: 'Děti' }).subscribe();
    controller.expectOne({ method: 'POST', url: '/api/tags' }).flush({});
    controller.expectOne({ method: 'GET', url: '/api/tags' }).flush([{ name: 'Penze' }]);
    const bodies = read(tags);

    expect(bodies).toEqual([]);
  });

  it('stays on the stored response when the fresh read fails', () => {
    const { tags, controller } = setup();
    const failures: unknown[] = [];

    read(tags);
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    const bodies: unknown[] = [];
    tags.listTags().subscribe({
      next: (body) => bodies.push(body),
      error: (error: unknown) => failures.push(error),
    });
    controller.expectOne('/api/tags').error(new ProgressEvent('error'));

    expect(bodies).toEqual([[{ name: 'Penze' }]]);
    expect(failures).toEqual([]);
  });

  it('answers a fresh read only from the server', () => {
    const { controller } = setup();
    const stocks = TestBed.inject(StocksService);
    const answers: unknown[] = [];

    stocks.getStock('ACME').subscribe();
    controller.expectOne('/api/stocks/ACME').flush({ symbol: 'ACME' });
    stocks.getStock('ACME', { context: freshRead() }).subscribe((stock) => {
      answers.push(stock);
    });

    expect(answers).toEqual([]);
  });

  it('forgets a response older than an access token', () => {
    vi.useFakeTimers();
    try {
      const { tags, controller } = setup();

      read(tags);
      controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
      vi.advanceTimersByTime(16 * 60 * 1000);
      const bodies = read(tags);

      expect(bodies).toEqual([]);
      controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    } finally {
      vi.useRealTimers();
    }
  });

  it('forgets every response on signing out', async () => {
    const { tags, session, controller } = setupWithSession();

    read(tags);
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    const signedOut = session.signOut();
    controller.expectOne('/api/auth/logout').flush(null);
    await signedOut;
    const bodies = read(tags);

    expect(bodies).toEqual([]);
    controller.expectOne('/api/tags').flush([]);
  });

  it('forgets every response when the session expires', () => {
    const { tags, controller } = setupWithSession();

    read(tags);
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    tags.listTags().subscribe({ error: () => undefined });
    controller.expectOne('/api/tags').flush(null, { status: 401, statusText: '401' });
    controller.expectOne('/api/auth/refresh').flush(null, { status: 401, statusText: '401' });
    const bodies = read(tags);

    expect(bodies).toEqual([]);
    controller.expectOne('/api/tags').flush([]);
  });

  it('does not store a read answered after signing out', async () => {
    const { tags, session, controller } = setupWithSession();

    read(tags);
    const signedOut = session.signOut();
    controller.expectOne('/api/auth/logout').flush(null);
    await signedOut;
    controller.expectOne('/api/tags').flush([{ name: 'Penze' }]);
    const bodies = read(tags);

    expect(bodies).toEqual([]);
    controller.expectOne('/api/tags').flush([]);
  });
});
