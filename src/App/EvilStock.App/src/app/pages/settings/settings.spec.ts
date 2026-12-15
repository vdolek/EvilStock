import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { Settings } from './settings';

describe('Settings', () => {
  it('renders', async () => {
    await render(Settings, { providers: [provideRouter([])] });

    expect(screen.getByRole('heading', { level: 1, name: 'Nastavení' })).toBeTruthy();
    expect(screen.getByRole('link', { name: /Účet/ }).getAttribute('href')).toBe('/settings/account');
  });
});
