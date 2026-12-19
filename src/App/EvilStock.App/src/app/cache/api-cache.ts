import { HttpResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';

const capacity = 30;

/** The last responses of the API's reads by address, the least recently used dropped first. */
@Injectable({ providedIn: 'root' })
export class ApiCache {
  private readonly responses = new Map<string, HttpResponse<unknown>>();

  get(key: string): HttpResponse<unknown> | undefined {
    const response = this.responses.get(key);
    if (response) {
      this.responses.delete(key);
      this.responses.set(key, response);
    }
    return response;
  }

  set(key: string, response: HttpResponse<unknown>): void {
    this.responses.delete(key);
    this.responses.set(key, response);
    if (this.responses.size > capacity) this.responses.delete(this.responses.keys().next().value ?? key);
  }

  clear(): void {
    this.responses.clear();
  }
}
