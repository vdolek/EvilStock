import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { fireEvent, render, screen } from '@testing-library/angular';
import type { Trading212EventItem } from '../../api/generated/model';
import { respond } from './fixtures';
import { Trading212Events } from './trading212-events';

const waiting: Trading212EventItem = {
  id: null,
  day: '2026-03-10',
  accountName: 'Invest',
  cashCurrency: 'CZK',
  heldTitles: [{ assetId: 'old', symbol: 'AAA', quantity: 10 }],
  newTitles: [{ value: 'ticker:NEW_US_EQ', symbol: 'NEW' }],
  entry: {
    sourceKeys: ['order:1'],
    kind: 'SpinOff',
    toTitle: 'ticker:NEW_US_EQ',
    toQuantity: 2.5,
    keepsAcquisitionDay: true,
  },
};

describe('Trading212Events', () => {
  it('enters a waiting spin-off with the title and the share the user chose', async () => {
    const view = await render(Trading212Events, { providers: [provideHttpClient(), provideHttpClientTesting()] });
    await respond('GET', '/api/trading212-events', { events: [waiting] });

    fireEvent.click(await screen.findByRole('button', { name: 'Zapsat' }));
    view.detectChanges();
    fireEvent.change(screen.getByLabelText('Původní titul'), { target: { value: 'old' } });
    fireEvent.input(screen.getByLabelText('Přejde z pořizovací ceny'), { target: { value: '18,5' } });
    view.detectChanges();
    expect(screen.getByText(/AAA zůstane 81,5 % pořizovací ceny/)).toBeTruthy();
    // The row's button and the dialog's share the name.
    for (const submit of screen.getAllByRole('button', { name: 'Zapsat' }).slice(1)) fireEvent.click(submit);

    const request = TestBed.inject(HttpTestingController).expectOne({ method: 'POST', url: '/api/trading212-events' });
    expect(request.request.body).toMatchObject({ fromAssetId: 'old', costPercent: 18.5, toQuantity: 2.5 });
  });
});
