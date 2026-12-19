import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, IncomeItem, IncomeRowItem } from '../../api/generated/model';
import { Component, input } from '@angular/core';
import { LineChart } from '../../ui/line-chart/line-chart';
import { Income, monthsText } from './income';
import { IncomeChart } from './income-chart';

/** Stands in for the chart, which needs a canvas. */
@Component({ selector: 'app-line-chart', template: '' })
class ChartStub {
  readonly label = input<string>();
  readonly days = input<unknown>();
  readonly series = input<unknown>();
  readonly columns = input<unknown>();
  readonly formatAxis = input<unknown>();
  readonly formatDay = input<unknown>();
  readonly tooltip = input<unknown>();
  readonly amounts = input<unknown>();
  readonly mark = input<unknown>();
  readonly tops = input<unknown>();
  readonly minColumnWidth = input<unknown>();
}

const classic: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [
    { id: '0193a000-0000-7000-8000-000000000101', name: 'Dividendy' },
    { id: '0193a000-0000-7000-8000-000000000102', name: 'Hotovost' },
  ],
};

const dividends = {
  portfolioId: classic.portfolios[0].id,
  name: 'Dividendy',
  platform: 'Portu',
  account: 'Klasický',
} as const;
const cash = {
  portfolioId: classic.portfolios[1].id,
  name: 'Hotovost',
  platform: 'Portu',
  account: 'Klasický',
} as const;

function row(changes: Partial<IncomeRowItem>): IncomeRowItem {
  return {
    key: 'Dividend:isin-IE0000000001',
    kind: 'Dividend',
    assetKey: 'isin-IE0000000001',
    assetKind: 'Fund',
    name: 'Fond',
    symbol: 'VHYL',
    portfolios: [dividends],
    payouts: 4,
    withheldTax: 30,
    net: 300,
    lastDay: '2026-09-24',
    yieldOnCost: 0.034,
    forecast: 320,
    ...changes,
  };
}

function income(changes: Partial<IncomeItem> = {}): IncomeItem {
  return {
    from: '2026-01-01',
    to: '2026-12-16',
    firstDay: '2024-01-02',
    net: 400,
    withheldTax: 30,
    monthCount: 11.5,
    monthlyAverage: 34.78,
    lastYear: 400,
    yearChange: 0.14,
    yield: 0.0186,
    forecast: 420,
    months: [],
    rows: [
      row({}),
      row({
        key: 'Interest:currency-CZK',
        kind: 'Interest',
        assetKey: 'currency-CZK',
        assetKind: 'Currency',
        symbol: 'CZK',
        portfolios: [cash],
        withheldTax: 0,
        net: 100,
        yieldOnCost: null,
        forecast: 100,
      }),
    ],
    rewardsWithoutPrice: 0,
    ...changes,
  };
}

let http: HttpTestingController;

/** The one request to `url` still open; a request the page dropped for a newer one does not count. */
function live(url: string): TestRequest {
  const requests = http.match((candidate) => candidate.url === url).filter((request) => !request.cancelled);
  expect(requests).toHaveLength(1);
  return requests[0];
}

function respond(body: IncomeItem = income()): Promise<TestRequest['request']> {
  return waitFor(() => {
    TestBed.tick();
    const request = live('/api/income');
    request.flush(body);
    return request.request;
  });
}

async function setup(address = '/') {
  const view = await render(Income, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    configureTestBed: (testBed) => {
      testBed.overrideComponent(IncomeChart, { remove: { imports: [LineChart] }, add: { imports: [ChartStub] } });
    },
  });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
  (await waitFor(() => http.expectOne('/api/accounts'))).flush([classic]);
  (await waitFor(() => http.expectOne('/api/tags'))).flush([]);
  return view;
}

describe('Income', () => {
  it('renders', async () => {
    await setup();
    await respond();

    expect(screen.getByRole('heading', { level: 1, name: 'Příjmy' })).toBeTruthy();
    expect(await screen.findByRole('table', { name: 'Po aktivech' })).toBeTruthy();
  });

  it('filters the rows by the kind of the address without asking again and totals the rows shown', async () => {
    await setup('/?kind=interest');
    await respond();

    const table = await screen.findByRole('table', { name: 'Po aktivech' });
    expect(within(table).queryByRole('row', { name: /VHYL/ })).toBeNull();
    expect(within(table).getByRole('row', { name: /Celkem/ }).textContent).toMatch(/100\sKč/);

    await userEvent.click(screen.getByRole('button', { name: 'Vše' }));

    expect(TestBed.inject(Router).url).toBe('/');
    http.expectNone((candidate) => candidate.url === '/api/income');
    await waitFor(() => {
      expect(within(table).getByRole('row', { name: /Celkem/ }).textContent).toMatch(/400\sKč/);
    });
  });

  it('shows the years of the address and switches to months without asking again', async () => {
    await setup('/?view=years');
    await respond();

    expect(await screen.findByRole('region', { name: 'Příjmy po letech' })).toBeTruthy();

    await userEvent.click(screen.getByRole('button', { name: 'Měsíce' }));

    expect(TestBed.inject(Router).url).toBe('/');
    http.expectNone((candidate) => candidate.url === '/api/income');
    expect(await screen.findByRole('region', { name: 'Příjmy po měsících' })).toBeTruthy();
  });

  it('shows a dash for the forecast of a period not ending today', async () => {
    await setup();
    await respond(income({ forecast: null, rows: [row({ forecast: null })] }));

    const tiles = await screen.findByRole('region', { name: 'Ukazatele' });
    expect(within(tiles).getByText('jen u období končícího dnes')).toBeTruthy();
    const table = screen.getByRole('table', { name: 'Po aktivech' });
    expect(within(table).getByRole('row', { name: /VHYL/ }).querySelector('.forecast')?.textContent.trim()).toBe('–');
  });

  it('links a dividend to its asset with the selection and an interest nowhere', async () => {
    await setup('/?period=year');
    await respond();

    const table = await screen.findByRole('table', { name: 'Po aktivech' });
    expect(within(table).getByRole('link', { name: 'VHYL' }).getAttribute('href')).toBe(
      '/assets/isin-IE0000000001?period=year',
    );
    expect(within(within(table).getByRole('row', { name: /CZK/ })).queryByRole('link')).toBeNull();
  });
});

describe('monthsText', () => {
  it('counts a part of a month in the plural of few', () => {
    expect(monthsText(59.64)).toBe('za 59,6 měsíce');
    expect(monthsText(1)).toBe('za 1 měsíc');
    expect(monthsText(12)).toBe('za 12 měsíců');
  });
});
