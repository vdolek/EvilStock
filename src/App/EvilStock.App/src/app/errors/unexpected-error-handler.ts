import { ErrorHandler, Injectable, inject } from '@angular/core';
import { UnexpectedErrors } from './unexpected-errors';

/** Everything Angular and the global listeners of the browser catch: logged, and shown when unexpected. */
@Injectable()
export class UnexpectedErrorHandler implements ErrorHandler {
  private readonly errors = inject(UnexpectedErrors);

  handleError(error: unknown): void {
    console.error('ERROR', error);
    try {
      this.errors.thrown(error);
    } catch (failure) {
      // Handing it back to this handler would loop.
      console.error('ERROR', failure);
    }
  }
}
