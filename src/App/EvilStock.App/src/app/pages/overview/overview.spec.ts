import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { Overview } from './overview';

describe('Overview', () => {
  it('renders', async () => {
    await render(Overview, { providers: [provideRouter([])] });

    expect(screen.getByRole('heading', { level: 1, name: 'Přehled investic' })).toBeTruthy();
  });
});
