import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { respond, state } from './fixtures';
import { PricePending } from './price-pending';

describe('PricePending', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('shows nothing for a download no import on the page started', async () => {
    await render(PricePending, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    await respond('GET', '/api/price-downloads', { ...state, pending: true });

    expect(screen.queryByRole('link')).toBeNull();
  });

  it('shows nothing after an import that started no download', async () => {
    const { fixture } = await render(PricePending, {
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    await respond('GET', '/api/price-downloads', state);

    fixture.componentInstance.refresh();
    await respond('GET', '/api/price-downloads', state);
    await fixture.whenStable();

    expect(screen.queryByRole('link')).toBeNull();
  });
});
