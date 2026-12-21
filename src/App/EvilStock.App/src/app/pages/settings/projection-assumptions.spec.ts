import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { ProjectionAssumptionsItem, UserSettingsItem } from '../../api/generated/model';
import { ProjectionAssumptions, parsePercent } from './projection-assumptions';

const defaults: ProjectionAssumptionsItem = {
  currency: { annualReturn: 0.03, annualVolatility: 0 },
  fund: { annualReturn: 0.07, annualVolatility: 0.16 },
  stock: { annualReturn: 0.07, annualVolatility: 0.3 },
  crypto: { annualReturn: 0.07, annualVolatility: 0.7 },
  priorMonths: 120,
};

const saved: UserSettingsItem = {
  privacy: null,
  projection: { ...defaults, stock: { annualReturn: 0.085, annualVolatility: 0.3 } },
  projectionDefault: defaults,
};

let http: HttpTestingController | undefined;

async function setup() {
  await render(ProjectionAssumptions, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  http = TestBed.inject(HttpTestingController);
  const controller = http;
  (await waitFor(() => controller.expectOne({ method: 'GET', url: '/api/settings' }))).flush(saved);
  await screen.findByRole('textbox', { name: 'Roční výnos: Akcie' });
  return controller;
}

describe('parsePercent', () => {
  it('reads a decimal comma, a minus and at most two decimals within the bounds', () => {
    expect(parsePercent('8,5', -50, 50)).toBe(8.5);
    expect(parsePercent(' −2.25 ', -50, 50)).toBe(-2.25);
    expect(parsePercent('1,234', -50, 50)).toBeUndefined();
    expect(parsePercent('51', -50, 50)).toBeUndefined();
    expect(parsePercent('', -50, 50)).toBeUndefined();
  });
});

describe('ProjectionAssumptions', () => {
  afterEach(() => {
    http?.verify();
    http = undefined;
  });

  it('renders the saved assumptions in percent beside the defaults', async () => {
    await setup();

    expect(screen.getByRole('heading', { level: 1, name: 'Předpoklady projekce' })).toBeTruthy();
    expect(screen.getByRole<HTMLInputElement>('textbox', { name: 'Roční výnos: Akcie' }).value).toBe('8,5');
    expect(screen.getByText('Výchozí 120. Deset let historie pak váží 50 %.')).toBeTruthy();
  });

  it('saves the assumptions as fractions', async () => {
    const controller = await setup();
    const user = userEvent.setup();
    const crypto = screen.getByRole('textbox', { name: 'Volatilita: Krypto' });

    await user.clear(crypto);
    await user.type(crypto, '55');
    await user.click(screen.getByRole('button', { name: 'Uložit' }));

    const save = await waitFor(() => controller.expectOne({ method: 'PUT', url: '/api/settings/projection' }));
    expect(save.request.body).toEqual({
      ...saved.projection,
      crypto: { annualReturn: 0.07, annualVolatility: 0.55 },
    });
    save.flush(null);
    expect(await screen.findByText('Předpoklady jsou uložené, projekce z nich počítá.')).toBeTruthy();
  });

  it('saves nothing while a field is out of its bounds', async () => {
    await setup();
    const user = userEvent.setup();
    const months = screen.getByRole('textbox', { name: 'Měsíce historie, které váží jako předpoklad' });

    await user.clear(months);
    await user.type(months, '0');
    await user.click(screen.getByRole('button', { name: 'Uložit' }));

    expect(await screen.findByText('Zadejte celý počet měsíců od 1 do 600.')).toBeTruthy();
  });

  it('returns to the defaults on a reset', async () => {
    const controller = await setup();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Obnovit výchozí' }));
    (await waitFor(() => controller.expectOne({ method: 'DELETE', url: '/api/settings/projection' }))).flush(null);

    await waitFor(() => {
      expect(screen.getByRole<HTMLInputElement>('textbox', { name: 'Roční výnos: Akcie' }).value).toBe('7');
    });
    expect(screen.getByText('Předpoklady jsou zase výchozí.')).toBeTruthy();
  });
});
