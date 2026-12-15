import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { Settings } from './settings';

describe('Settings', () => {
  afterEach(() => {
    localStorage.clear();
  });

  it('renders', async () => {
    await render(Settings, { providers: [provideRouter([])] });

    expect(screen.getByRole('heading', { level: 1, name: 'Nastavení' })).toBeTruthy();
    expect(screen.getByRole('link', { name: /Účet/ }).getAttribute('href')).toBe('/settings/account');
  });

  it('keeps the private mode on for the next visit on this device', async () => {
    await render(Settings, { providers: [provideRouter([])] });
    await userEvent.setup().click(screen.getByRole('switch', { name: 'Soukromý režim' }));
    TestBed.tick();

    TestBed.resetTestingModule();
    document.body.innerHTML = '';
    await render(Settings, { providers: [provideRouter([])] });

    expect(screen.getByRole('switch', { name: 'Soukromý režim' }).getAttribute('aria-checked')).toBe('true');
  });
});
