import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, input } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor } from '@testing-library/angular';
import type { AccountItem, InvestmentHistoryItem, TagItem } from '../../api/generated/model';
import { ValueCard } from '../../investments/value-card/value-card';
import { pragueDay } from '../../ui/calendar/day';
import { LineChart } from '../../ui/line-chart/line-chart';
import { Detail } from './detail';

/** Stands in for the chart, which needs a canvas. */
@Component({ selector: 'app-line-chart', template: '' })
class ChartStub {
  readonly label = input<unknown>();
  readonly days = input<unknown>();
  readonly series = input<unknown>();
  readonly zeroLine = input<unknown>();
  readonly formatAxis = input<unknown>();
  readonly formatDay = input<unknown>();
  readonly tooltip = input<unknown>();
  readonly amounts = input<unknown>();
  readonly selectable = input<unknown>();
  readonly markers = input<unknown>();
  readonly columns = input<unknown>();
}

const portfolioId = '0193a000-0000-7000-8000-000000000101';
const classic: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [
    { id: portfolioId, name: 'Akciové' },
    { id: '0193a000-0000-7000-8000-000000000102', name: 'Dluhopisové' },
  ],
};
const dip: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000002',
  platform: 'Portu',
  name: 'DIP',
  portfolios: [{ id: '0193a000-0000-7000-8000-000000000103', name: 'Penzijní' }],
};
const stocks: TagItem = { id: '0193a000-0000-7000-8000-000000000901', name: 'Akcie', portfolioIds: [portfolioId] };

const today = pragueDay(new Date());

function history(): InvestmentHistoryItem {
  const period = {
    from: '2026-01-02',
    to: today,
    deposits: 100_000,
    withdrawals: 0,
    profit: 20_000,
    timeWeightedReturn: 0.2,
    timeWeightedReturnAnnual: null,
    moneyWeightedReturn: 0.19,
    moneyWeightedReturnAnnual: null,
  };
  return {
    days: [
      {
        day: today,
        value: 120_000,
        deposits: 0,
        withdrawals: 0,
        invested: 100_000,
        profit: 20_000,
        outflows: 0,
        investedOutflows: 0,
        periodProfit: 20_000,
        timeWeightedReturn: 0,
      },
    ],
    period,
    total: period,
    portfolios: [
      {
        portfolioId,
        name: 'Akciové',
        platform: 'Portu',
        account: 'Klasický',
        value: 120_000,
        invested: 100_000,
        profit: 20_000,
        timeWeightedReturn: 0.2,
        timeWeightedReturnAnnual: null,
        dataAsOf: today,
      },
    ],
    tags: [],
    assetsWithoutPrice: [],
    inflows: [],
    outflows: [],
    unpairedTransfers: 0,
    pricesAsOf: null,
  };
}

let http: HttpTestingController;

async function setup(inputs: { portfolioId?: string; tagId?: string }, address: string) {
  await render(Detail, {
    inputs,
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    configureTestBed: (testBed) => {
      testBed.overrideComponent(ValueCard, { remove: { imports: [LineChart] }, add: { imports: [ChartStub] } });
    },
  });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
  (await waitFor(() => http.expectOne('/api/accounts'))).flush([classic, dip]);
  (await waitFor(() => http.expectOne('/api/tags'))).flush([stocks]);
}

async function historyRequest() {
  return waitFor(() => http.expectOne((request) => request.url === '/api/investment-history'));
}

describe('Detail', () => {
  it('shows the portfolio alone and keeps the selection of the overview for the way back', async () => {
    await setup({ portfolioId }, `/?mode=tags&tags=${stocks.id}&period=year`);

    const request = await historyRequest();
    expect(request.request.params.getAll('portfolioIds')).toEqual([portfolioId]);
    expect(request.request.params.has('tagIds')).toBe(false);
    request.flush(history());

    expect(await screen.findByRole('heading', { level: 1, name: 'Akciové' })).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Přehled' }).getAttribute('href')).toBe(
      `/?mode=tags&tags=${stocks.id}&period=year`,
    );
    expect(screen.getByRole('link', { name: 'Klasický' }).getAttribute('href')).toContain(
      `portfolios=${portfolioId},0193a000-0000-7000-8000-000000000102`,
    );
  });

  it('shows the portfolios without a tag', async () => {
    await setup({ tagId: 'untagged' }, '/');

    const request = await historyRequest();
    expect(request.request.params.get('untagged')).toBe('true');
    expect(request.request.params.has('portfolioIds')).toBe(false);
    request.flush(history());

    expect(await screen.findByRole('heading', { level: 1, name: 'Bez štítku' })).toBeTruthy();
    expect(screen.getByRole('table', { name: 'Portfolia štítku' })).toBeTruthy();
  });

  it('says so when there is no such portfolio', async () => {
    await setup({ portfolioId: '0193a000-0000-7000-8000-000000000999' }, '/');

    expect(await screen.findByText('Takové portfolio tu není.')).toBeTruthy();
    http.expectNone((request) => request.url === '/api/investment-history');
  });
});
