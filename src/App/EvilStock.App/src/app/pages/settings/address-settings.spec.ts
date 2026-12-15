import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { AddressSettings } from './address-settings';

describe('AddressSettings', () => {
  it('renders', async () => {
    await render(AddressSettings, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });

    expect(screen.getByRole('heading', { level: 1, name: 'Adresy peněženky' })).toBeTruthy();
  });
});
