import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { amountScale } from '../../ui/private/amount-scale';
import { Settings } from './settings';

describe('Settings', () => {
  afterEach(() => {
    localStorage.clear();
    amountScale.set(1);
  });

  it('renders', async () => {
    await render(Settings, { providers: [provideRouter([])] });

    expect(screen.getByRole('heading', { level: 1, name: 'Nastavení' })).toBeTruthy();
    expect(screen.getByRole('link', { name: /Účet/ }).getAttribute('href')).toBe('/settings/account');
  });

  it('keeps the chosen private mode for the next visit on this device and describes it', async () => {
    await render(Settings, { providers: [provideRouter([])] });
    await userEvent.setup().click(screen.getByRole('button', { name: 'Upravit' }));
    TestBed.tick();

    TestBed.resetTestingModule();
    document.body.innerHTML = '';
    await render(Settings, { providers: [provideRouter([])] });

    expect(screen.getByRole('button', { name: 'Upravit' }).getAttribute('aria-pressed')).toBe('true');
    expect(screen.getByText(/ukáže náhodné/)).toBeTruthy();
  });
});
