import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { TagSettings } from './tag-settings';

describe('TagSettings', () => {
  it('renders', async () => {
    await render(TagSettings, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });

    expect(screen.getByRole('heading', { level: 1, name: 'Štítky' })).toBeTruthy();
  });
});
