import { HttpErrorResponse } from '@angular/common/http';
import { DOCUMENT, Injectable, inject, signal, untracked } from '@angular/core';
import {
  ErrorReport,
  pathOf,
  problemOf,
  sourceUnavailable,
  statusText,
  traceIdOf,
  withoutAddressParameters,
} from './error-report';

const moduleNotLoaded = /dynamically imported module|importing a module script failed|loading (?:css )?chunk/i;
// A request that could not be fetched: a lost connection.
const requestNotSent = /^failed to fetch|networkerror when attempting to fetch|^load failed/i;

/** Whether a lazy module did not load. */
export function isModuleLoadFailure(thrown: unknown): boolean {
  if (typeof thrown !== 'object' || thrown === null) return false;
  const { name, message } = thrown as Partial<Error>;
  return name === 'ChunkLoadError' || moduleNotLoaded.test(message ?? '');
}

/** Whether something thrown in the browser is a fault of the application; a server error comes from its request. */
export function isUnexpected(thrown: unknown): boolean {
  if (thrown instanceof HttpErrorResponse) return false;
  if (typeof thrown !== 'object' || thrown === null) return true;

  const { name, message, cause } = thrown as Partial<Error>;
  if (cause instanceof HttpErrorResponse) return false;
  if (name === 'AbortError' || name === 'TimeoutError' || isModuleLoadFailure(thrown)) return false;

  const text = message ?? '';
  // `Script error.` is all the browser tells of a script of another origin.
  return !requestNotSent.test(text) && !text.includes('ResizeObserver loop') && !text.startsWith('Script error');
}

/** The unexpected error the dialog shows; while it does, further ones are dropped. */
@Injectable({ providedIn: 'root' })
export class UnexpectedErrors {
  private readonly document = inject(DOCUMENT);
  private readonly current = signal<ErrorReport | undefined>(undefined);

  private pending: ErrorReport | undefined;

  readonly report = this.current.asReadonly();

  /** A response of the API with a status of 500 to 599; a Blob body is read first. */
  serverFailed(method: string, url: string, response: HttpErrorResponse): void {
    const report = (body: unknown): void => {
      if (problemOf(body).type === sourceUnavailable) return;
      this.show(() => ({
        source: 'server',
        error: statusText(response.status),
        traceId: traceIdOf(body),
        request: `${method} ${pathOf(url)}`,
        page: this.document.location.pathname,
        time: new Date(),
      }));
    };

    const body: unknown = response.error;
    if (!(body instanceof Blob)) report(body);
    else
      void body.text().then(report, () => {
        report(undefined);
      });
  }

  thrown(thrown: unknown): void {
    if (!isUnexpected(thrown)) return;
    this.show(() => {
      const error = thrown instanceof Error ? thrown : undefined;
      return {
        source: 'browser',
        error: withoutAddressParameters(error ? `${error.name}: ${error.message}` : `Error: ${String(thrown)}`),
        page: this.document.location.pathname,
        time: new Date(),
        stack: error?.stack && withoutAddressParameters(error.stack, true),
      };
    });
  }

  close(): void {
    this.current.set(undefined);
  }

  private show(report: () => ErrorReport): void {
    if (this.pending || untracked(this.current)) return;
    this.pending = report();
    // A render error arrives inside the running change detection, which does not run again for a signal written now.
    queueMicrotask(() => {
      this.current.set(this.pending);
      this.pending = undefined;
    });
  }
}
