import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';

import { Import } from './import';

describe('Import', () => {
  it('renders', async () => {
    await render(Import, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });

    expect(screen.getByRole('heading', { level: 1, name: 'Import' })).toBeTruthy();
  });
});
