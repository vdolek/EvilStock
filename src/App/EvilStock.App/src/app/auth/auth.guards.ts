import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { returnQuery } from './return-url';
import { Session } from './session';

/** Lets a signed-in user in; anybody else goes to the sign-in page, which brings them back. */
export const signedInGuard: CanActivateFn = async (_route, state) => {
  const session = inject(Session);
  const router = inject(Router);

  // A server that cannot answer leaves the sign-in page, which works again once it can.
  const signedIn = await session.check().catch(() => false);

  return signedIn || router.createUrlTree(['/login'], { queryParams: returnQuery(state.url) });
};

/** Sends a signed-in user from the sign-in page to the application. */
export const signedOutGuard: CanActivateFn = async () => {
  const session = inject(Session);
  const router = inject(Router);

  const signedIn = await session.check().catch(() => false);

  return !signedIn || router.createUrlTree(['/']);
};
