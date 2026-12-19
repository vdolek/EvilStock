import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { SourceStatuses } from './source-statuses';

@Component({ template: '' })
class Blank {}

async function setup() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: '**', component: Blank }])],
  });
  TestBed.inject(SourceStatuses);
  const controller = TestBed.inject(HttpTestingController);
  const router = TestBed.inject(Router);
  const visit = async (url: string) => {
    await router.navigateByUrl(url);
    TestBed.tick();
  };
  const statuses = () => {
    const requests = controller.match('/api/source-statuses');
    for (const request of requests) request.flush([]);
    return requests;
  };
  await visit('/');
  return { visit, statuses, controller };
}

describe('SourceStatuses', () => {
  afterEach(() => {
    vi.useRealTimers();
  });

  it('reads the sources again on the pages of the import and elsewhere only after a minute', async () => {
    vi.useFakeTimers({ toFake: ['Date'] });
    const { visit, statuses } = await setup();
    statuses();

    await visit('/transactions');
    expect(statuses()).toHaveLength(0);

    await visit('/import/portu');
    expect(statuses()).toHaveLength(1);

    vi.setSystemTime(Date.now() + 60_000);
    await visit('/allocation');
    expect(statuses()).toHaveLength(1);
  });
});
