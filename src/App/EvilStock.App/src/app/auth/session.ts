import { HttpErrorResponse } from '@angular/common/http';
import { DOCUMENT, Injectable, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, firstValueFrom, map, of, shareReplay, throwError } from 'rxjs';
import { AuthService } from '../api/generated/auth/auth.service';
import type { LoginRequest, SignedInUser } from '../api/generated/model';
import { ApiCache } from '../cache/api-cache';
import { returnQuery } from './return-url';

/** How a refresh ended: a new session, another tab's rotation the caller can retry on, or no session. */
export type RefreshOutcome = 'refreshed' | 'superseded' | 'signed-out';

/** The signed-in user; `undefined` until the first check, `null` when nobody is signed in. */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly cache = inject(ApiCache);
  private readonly document = inject(DOCUMENT);

  private readonly userState = signal<SignedInUser | null | undefined>(undefined);
  private refreshing: Observable<RefreshOutcome> | undefined;

  readonly user = this.userState.asReadonly();

  /** Resolves whether anybody is signed in; the API client refreshes an expired access token on the way. */
  async check(): Promise<boolean> {
    if (this.userState() === undefined) {
      try {
        this.userState.set(await firstValueFrom(this.auth.getSignedInUser()));
      } catch (error) {
        if (!(error instanceof HttpErrorResponse && error.status === 401)) throw error;
        this.userState.set(null);
      }
    }

    return this.userState() !== null;
  }

  async signIn(request: LoginRequest): Promise<void> {
    this.cache.clear();
    this.userState.set(await firstValueFrom(this.auth.login(request)));
  }

  /** Forgets the user only once the server ended the session; a failure leaves them signed in and throws. */
  async signOut(): Promise<void> {
    await firstValueFrom(this.auth.logout());
    await this.forget();
  }

  /** Ends the user's session on every device, this one included; a failure leaves them signed in and throws. */
  async signOutEverywhere(): Promise<void> {
    await firstValueFrom(this.auth.logoutEverywhere());
    await this.forget();
  }

  private async forget(): Promise<void> {
    this.cache.clear();
    this.userState.set(null);
    try {
      await this.router.navigate(['/login']);
    } catch {
      // The session has ended; a new deployment may have replaced the page's files, so the whole app loads again.
      this.document.location.assign('/login');
    }
  }

  /** One refresh at a time: concurrent requests that hit an expired access token share it. */
  refresh(): Observable<RefreshOutcome> {
    this.refreshing ??= this.auth.refreshSession().pipe(
      map((user): RefreshOutcome => {
        this.userState.set(user);
        return 'refreshed';
      }),
      catchError((error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 409) return of<RefreshOutcome>('superseded');
        if (error instanceof HttpErrorResponse && error.status === 401) return of<RefreshOutcome>('signed-out');
        return throwError(() => error);
      }),
      finalize(() => {
        this.refreshing = undefined;
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    );

    return this.refreshing;
  }

  /** Forgets an expired session and opens the sign-in page, which returns to the current page after signing in. */
  expired(): void {
    const wasSignedIn = Boolean(this.userState());
    this.userState.set(null);
    this.cache.clear();

    if (wasSignedIn) void this.router.navigate(['/login'], { queryParams: returnQuery(this.router.url) });
  }
}
