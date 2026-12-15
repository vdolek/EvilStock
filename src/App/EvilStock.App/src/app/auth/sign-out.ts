import { Injectable, inject, signal } from '@angular/core';
import { Session } from './session';

/** The sign-out every page offers; a failure stays until the next attempt, and the layout shows it. */
@Injectable({ providedIn: 'root' })
export class SignOut {
  private readonly session = inject(Session);

  readonly busy = signal(false);
  readonly failed = signal(false);

  async run(): Promise<void> {
    this.busy.set(true);
    this.failed.set(false);
    try {
      await this.session.signOut();
    } catch {
      this.failed.set(true);
    } finally {
      this.busy.set(false);
    }
  }
}
