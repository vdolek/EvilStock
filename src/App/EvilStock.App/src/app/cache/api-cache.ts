import { HttpContext, HttpContextToken, HttpResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';

const capacity = 30;

// The lifetime of an access token: an older response may belong to a session that ended in another tab.
const maxAge = 15 * 60 * 1000;

const freshOnly = new HttpContextToken(() => false);

/** A stored response with its body as JSON, to compare a fresh body with. */
export interface CachedResponse {
  readonly response: HttpResponse<unknown>;
  readonly json: string;
}

/** The context of a read that waits for the server: a single answer, or the state of a running download. */
export function freshRead(): HttpContext {
  return new HttpContext().set(freshOnly, true);
}

/** Whether a read asked for the server's answer only. */
export function isFreshRead(context: HttpContext): boolean {
  return context.get(freshOnly);
}

interface Entry {
  readonly cached: CachedResponse;
  readonly stored: number;
}

/**
 * The last responses of the API's reads by address for the lifetime of an access token, the least recently used
 * dropped first; `generation` counts the clears, so a read answered after a write does not store what it changed.
 */
@Injectable({ providedIn: 'root' })
export class ApiCache {
  private readonly responses = new Map<string, Entry>();
  private cleared = 0;

  get generation(): number {
    return this.cleared;
  }

  get(key: string): CachedResponse | undefined {
    const entry = this.responses.get(key);
    if (!entry) return undefined;
    this.responses.delete(key);
    if (Date.now() - entry.stored > maxAge) return undefined;
    this.responses.set(key, entry);
    return entry.cached;
  }

  set(key: string, cached: CachedResponse, generation: number): void {
    if (generation !== this.cleared) return;
    this.responses.delete(key);
    this.responses.set(key, { cached, stored: Date.now() });
    if (this.responses.size > capacity) this.responses.delete(this.responses.keys().next().value ?? key);
  }

  clear(): void {
    this.cleared++;
    this.responses.clear();
  }
}
