import { HttpContext, HttpContextToken, HttpResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';

const capacity = 30;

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

/**
 * The last responses of the API's reads by address, the least recently used dropped first; `generation` counts the
 * clears, so a read answered after a write does not store what the write changed.
 */
@Injectable({ providedIn: 'root' })
export class ApiCache {
  private readonly responses = new Map<string, CachedResponse>();
  private cleared = 0;

  get generation(): number {
    return this.cleared;
  }

  get(key: string): CachedResponse | undefined {
    const cached = this.responses.get(key);
    if (cached) {
      this.responses.delete(key);
      this.responses.set(key, cached);
    }
    return cached;
  }

  set(key: string, cached: CachedResponse, generation: number): void {
    if (generation !== this.cleared) return;
    this.responses.delete(key);
    this.responses.set(key, cached);
    if (this.responses.size > capacity) this.responses.delete(this.responses.keys().next().value ?? key);
  }

  clear(): void {
    this.cleared++;
    this.responses.clear();
  }
}
