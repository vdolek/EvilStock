import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { AppVersion } from './app-version';

describe('AppVersion', () => {
  it('opens the commit of the build from the version', async () => {
    await render(AppVersion, { providers: [provideHttpClient(), provideHttpClientTesting()] });
    TestBed.inject(HttpTestingController).expectOne('/version').flush({
      version: '1.2.3',
      commit: '0123456789abcdef0123456789abcdef01234567',
      committedAt: '2026-12-08T10:15:00Z',
      builtAt: '2026-12-08T10:20:00Z',
    });

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Verze 1.2.3' }));

    expect((await screen.findByRole('dialog', { name: 'O aplikaci' })).textContent).toContain('0123456');
  });
});
