import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { RunningEnvironment } from './running-environment';

async function warningIn(environment: { name: string; isProduction: boolean }): Promise<string | undefined> {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const running = TestBed.inject(RunningEnvironment);
  TestBed.tick();
  TestBed.inject(HttpTestingController).expectOne('/api/environment').flush(environment);
  await TestBed.inject(ApplicationRef).whenStable();
  return running.warning();
}

describe('RunningEnvironment', () => {
  it('warns of an environment other than production by its name', async () => {
    expect(await warningIn({ name: 'Staging', isProduction: false })).toBe('Staging');
  });

  it('warns of nothing in production', async () => {
    expect(await warningIn({ name: 'Production', isProduction: true })).toBeUndefined();
  });
});
