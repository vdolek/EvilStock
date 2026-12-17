import { Injectable, signal } from '@angular/core';
import type { IsActiveMatchOptions, Params } from '@angular/router';

/** The selection and period last chosen on an investment page, which the navigation carries to the others. */
@Injectable({ providedIn: 'root' })
export class InvestmentLinks {
  readonly params = signal<Params>({});
}

/** A link of the navigation is active on its page whatever its query. */
export const pageActive: IsActiveMatchOptions = {
  paths: 'exact',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};
