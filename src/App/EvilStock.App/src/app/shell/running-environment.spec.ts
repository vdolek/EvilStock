import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef, Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RunningEnvironment } from './running-environment';

@Component({ template: '' })
class Blank {}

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

  it('reads again on the next page after a failed read', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: '**', component: Blank }])],
    });
    const running = TestBed.inject(RunningEnvironment);
    const controller = TestBed.inject(HttpTestingController);
    const stable = () => TestBed.inject(ApplicationRef).whenStable();
    TestBed.tick();
    controller.expectOne('/api/environment').flush(null, { status: 502, statusText: '502' });
    await stable();

    await TestBed.inject(Router).navigateByUrl('/transactions');
    TestBed.tick();
    controller.expectOne('/api/environment').flush({ name: 'Staging', isProduction: false });
    await stable();

    expect(running.warning()).toBe('Staging');
  });
});
