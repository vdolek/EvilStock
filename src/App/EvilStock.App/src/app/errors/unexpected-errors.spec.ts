import { HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, ErrorHandler, inject, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { bootstrapApplication } from '@angular/platform-browser';
import { TagsService } from '../api/generated/tags/tags.service';
import { serverErrorInterceptor } from './server-error.interceptor';
import { UnexpectedErrorHandler } from './unexpected-error-handler';
import { UnexpectedErrors, isUnexpected } from './unexpected-errors';

const trace = '0af7651916cd43dd8448eb211c80319c';

function setup() {
  TestBed.configureTestingModule({
    providers: [
      { provide: ErrorHandler, useClass: UnexpectedErrorHandler },
      provideHttpClient(withInterceptors([serverErrorInterceptor])),
      provideHttpClientTesting(),
    ],
  });
  return {
    errors: TestBed.inject(UnexpectedErrors),
    handler: TestBed.inject(ErrorHandler),
    tags: TestBed.inject(TagsService),
    controller: TestBed.inject(HttpTestingController),
  };
}

function failure(status: number): HttpErrorResponse {
  return new HttpErrorResponse({ status });
}

/** The report is set after the running task, so that a change detection picks it up. */
async function reported(): Promise<void> {
  await Promise.resolve();
}

@Component({ selector: 'app-broken', template: '{{ render() }}' })
class Broken {
  render(): string {
    throw new Error('render failed');
  }
}

@Component({
  selector: 'app-probe',
  imports: [Broken],
  template: '@if (broken()) {<app-broken />}<p>{{ errors.report()?.error }}</p>',
})
class Probe {
  readonly broken = signal(false);
  protected readonly errors = inject(UnexpectedErrors);
}

describe('unexpected errors', () => {
  beforeEach(() => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('takes a thrown error and a rejection with anything', () => {
    for (const thrown of [new TypeError('x is not a function'), new Error('boom'), 'boom', undefined])
      expect(isUnexpected(thrown)).toBe(true);
  });

  it('leaves out lost connections, aborts, browser notices and errors of a request', () => {
    const ignored = [
      failure(0),
      failure(404),
      failure(500),
      new Error('wrapped', { cause: failure(500) }),
      new DOMException('aborted', 'AbortError'),
      new DOMException('timed out', 'TimeoutError'),
      new TypeError('Failed to fetch'),
      new TypeError('Failed to fetch dynamically imported module: /chunk-A.js'),
      new TypeError('Importing a module script failed.'),
      new Error('ResizeObserver loop completed with undelivered notifications.'),
      new Error('Script error.'),
    ];

    expect(ignored.filter(isUnexpected)).toEqual([]);
  });

  it('reports a response of 500 to 599 without the body', async () => {
    const { errors, handler, tags, controller } = setup();

    tags.renameTag('128', { name: 'secret' }).subscribe({
      // The page lets the error through: it still opens one dialog.
      error: (error: unknown) => {
        handler.handleError(error);
      },
    });
    controller
      .expectOne('/api/tags/128')
      .flush(
        { traceId: `00-${trace}-b7ad6b7169203331-01`, detail: 'secret' },
        { status: 500, statusText: 'Internal Server Error' },
      );
    await reported();

    expect(errors.report()).toMatchObject({
      source: 'server',
      error: '500 Internal Server Error',
      traceId: trace,
      request: 'PUT /api/tags/128',
    });
    expect(JSON.stringify(errors.report())).not.toContain('secret');
  });

  it('reports no lost connection and no 4xx response', async () => {
    const { errors, tags, controller } = setup();

    for (const status of [400, 401, 404, 409]) {
      tags.listTags().subscribe({ error: () => undefined });
      controller.expectOne('/api/tags').flush(null, { status, statusText: String(status) });
    }
    tags.listTags().subscribe({ error: () => undefined });
    controller.expectOne('/api/tags').error(new ProgressEvent('error'));
    await reported();

    expect(errors.report()).toBeUndefined();
  });

  it('leaves a 5xx answered for an unavailable source to the page, and reports one of a proxy', async () => {
    const { errors, tags, controller } = setup();

    for (const status of [502, 503]) {
      tags.listTags().subscribe({ error: () => undefined });
      controller
        .expectOne('/api/tags')
        .flush({ type: 'urn:evilstock:source-unavailable' }, { status, statusText: String(status) });
      await reported();
      expect(errors.report()).toBeUndefined();

      tags.listTags().subscribe({ error: () => undefined });
      controller.expectOne('/api/tags').flush('<html>proxy</html>', { status, statusText: String(status) });
      await reported();
      expect(errors.report()?.error).toContain(String(status));
      errors.close();
    }
  });

  it('reads the trace id of a failed download from its Blob body', async () => {
    const { errors } = setup();
    const body = new Blob([JSON.stringify({ traceId: trace })], { type: 'application/problem+json' });

    errors.serverFailed('GET', '/api/tax-report/export', new HttpErrorResponse({ status: 500, error: body }));

    await vi.waitFor(() => {
      expect(errors.report()?.traceId).toBe(trace);
    });
  });

  it('keeps no address parameters in the message and the stack', async () => {
    const { errors } = setup();
    const error = new Error('no https://example.com/api/assets?key=secret#part here');
    error.stack = 'Error\n    at x (https://example.com/main.js?key=secret:4:13)\n    at /chunk.js#secret:1:2';

    errors.thrown(error);
    await reported();

    expect(errors.report()?.error).toBe('Error: no https://example.com/api/assets here');
    expect(errors.report()?.stack).toBe('Error\n    at x (https://example.com/main.js:4:13)\n    at /chunk.js:1:2');
  });

  it('shows an error thrown while a page renders, without another change', async () => {
    document.body.appendChild(document.createElement('app-probe'));
    const application = await bootstrapApplication(Probe, {
      providers: [{ provide: ErrorHandler, useClass: UnexpectedErrorHandler }],
    });

    (application.components[0]?.instance as Probe).broken.set(true);

    await vi.waitFor(() => {
      expect(document.querySelector('app-probe p')?.textContent).toBe('Error: render failed');
    });
    application.destroy();
    document.querySelector('app-probe')?.remove();
  });

  it('keeps the first error while the dialog is open and drops the others', async () => {
    const { errors, handler } = setup();

    handler.handleError(new Error('first'));
    handler.handleError(new Error('second'));
    await reported();
    handler.handleError(new Error('third'));
    await reported();

    expect(errors.report()?.error).toBe('Error: first');
    errors.close();
    expect(errors.report()).toBeUndefined();
    expect(console.error).toHaveBeenCalledTimes(3);
  });

  it('does not loop when showing the error fails', () => {
    const { errors, handler } = setup();
    vi.spyOn(errors, 'thrown').mockImplementation(() => {
      throw new Error('cannot show');
    });

    expect(() => {
      handler.handleError(new Error('boom'));
    }).not.toThrow();
  });
});
