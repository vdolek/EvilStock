import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { InvestmentLinks } from '../../investments/investment-links';
import { Analyses } from './analyses';

describe('Analyses', () => {
  it('renders the analyses with the selection and period of the investment pages', async () => {
    await render(Analyses, { providers: [provideRouter([])] });
    TestBed.inject(InvestmentLinks).params.set({ period: 'year' });
    TestBed.tick();

    expect(screen.getByRole('heading', { level: 1, name: 'Analýzy' })).toBeTruthy();
    expect(screen.getByRole('link', { name: /Projekce/ }).getAttribute('href')).toBe('/projection?period=year');
  });
});
