import { signal } from '@angular/core';

/** Amounts and quantities show multiplied by it: 1, or the random factor of the sample amounts. */
export const amountScale = signal(1);

/** `value` as it shows: multiplied by the factor of the sample amounts. */
export function scaled(value: number): number {
  return value * amountScale();
}
