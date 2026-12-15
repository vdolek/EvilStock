import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { Settings } from './settings';

describe('Settings', () => {
  afterEach(() => {
    localStorage.clear();
    document.documentElement.classList.remove('private-mode');
  });

  it('renders', async () => {
    await render(Settings, { providers: [provideRouter([])] });

    expect(screen.getByRole('heading', { level: 1, name: 'Nastavení' })).toBeTruthy();
    expect(screen.getByRole('link', { name: /Účet/ }).getAttribute('href')).toBe('/settings/account');
  });

  it('turns on the private mode for the whole page and this device', async () => {
    await render(Settings, { providers: [provideRouter([])] });

    await userEvent.setup().click(screen.getByRole('switch', { name: /Soukromý režim/ }));
    TestBed.tick();

    expect(screen.getByRole('switch', { name: /Soukromý režim/ }).getAttribute('aria-checked')).toBe('true');
    expect(document.documentElement.classList.contains('private-mode')).toBe(true);
    expect(localStorage.getItem('evilstock.private-mode')).toBe('on');
  });

  it('starts in the private mode the device remembers', async () => {
    localStorage.setItem('evilstock.private-mode', 'on');

    await render(Settings, { providers: [provideRouter([])] });

    expect(screen.getByRole('switch', { name: /Soukromý režim/ }).getAttribute('aria-checked')).toBe('true');
  });
});
