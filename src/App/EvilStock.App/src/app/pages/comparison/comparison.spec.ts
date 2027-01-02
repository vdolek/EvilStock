import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type {
  AccountItem,
  BenchmarkComparisonItem,
  BenchmarkItem,
  BenchmarkResultItem,
} from '../../api/generated/model';
import { Component, input } from '@angular/core';
import { ChartSeries, LineChart } from '../../ui/line-chart/line-chart';
import { Comparison, comparisonRows } from './comparison';
import { ComparisonCharts } from './comparison-charts';

/** Stands in for the chart, which needs a canvas. */
@Component({ selector: 'app-line-chart', template: '' })
class ChartStub {
  readonly label = input<string>();
  readonly days = input<unknown>();
  readonly series = input<readonly ChartSeries[]>([]);
  readonly formatAxis = input<unknown>();
  readonly formatDay = input<unknown>();
  readonly tooltip = input<unknown>();
  readonly amounts = input<unknown>();
  readonly zeroLine = input<unknown>();
  readonly selectable = input<unknown>();
}

const classic: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [{ id: '0193a000-0000-7000-8000-000000000101', name: 'Akciové' }],
};

function result(changes: Partial<BenchmarkResultItem> = {}): BenchmarkResultItem {
  return {
    return: 0.1,
    returnAnnual: null,
    returnDifference: 0.02,
    returnDifferenceAnnual: null,
    shadowValue: 1100,
    moneyWeightedReturn: 0.1,
    moneyWeightedReturnAnnual: null,
    valueDifference: 20,
    days: [],
    years: [],
    ...changes,
  };
}

function comparison(benchmarks: BenchmarkItem[]): BenchmarkComparisonItem {
  return {
    period: {
      from: '2026-01-02',
      to: '2026-12-16',
      deposits: 1000,
      withdrawals: 0,
      profit: 120,
      timeWeightedReturn: 0.12,
      timeWeightedReturnAnnual: null,
      moneyWeightedReturn: 0.12,
      moneyWeightedReturnAnnual: null,
    },
    firstDay: '2026-01-02',
    value: 1120,
    days: [{ day: '2026-12-16', value: 1120, deposited: 1000, timeWeightedReturn: 0.12 }],
    years: [],
    benchmarks,
    assetsWithoutPrice: [],
  };
}

const defaults = comparison([
  { benchmark: 'Sp500', firstDay: '2015-01-02', lastDay: '2026-12-16', result: result() },
  { benchmark: 'MsciWorld', firstDay: '2015-01-02', lastDay: '2026-12-16', result: result({ return: 0.08 }) },
]);

let http: HttpTestingController;

/** The one request to `url` still open; a request the page dropped for a newer one does not count. */
function live(url: string): TestRequest {
  const requests = http.match((candidate) => candidate.url === url).filter((request) => !request.cancelled);
  expect(requests).toHaveLength(1);
  return requests[0];
}

function respond(body: BenchmarkComparisonItem = defaults): Promise<TestRequest['request']> {
  return waitFor(() => {
    TestBed.tick();
    const request = live('/api/benchmark-comparison');
    request.flush(body);
    return request.request;
  });
}

async function setup(address = '/') {
  await render(Comparison, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    configureTestBed: (testBed) => {
      testBed.overrideComponent(ComparisonCharts, { remove: { imports: [LineChart] }, add: { imports: [ChartStub] } });
    },
  });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
  (await waitFor(() => http.expectOne('/api/accounts'))).flush([classic]);
  (await waitFor(() => http.expectOne('/api/tags'))).flush([]);
}

describe('Comparison', () => {
  it('renders', async () => {
    await setup();
    await respond();

    expect(screen.getByRole('heading', { level: 1, name: 'Srovnání' })).toBeTruthy();
    expect(await screen.findByRole('table', { name: 'Srovnání za období' })).toBeTruthy();
  });

  it('warns about what the selection held without a price', async () => {
    await setup();
    await respond({ ...defaults, assetsWithoutPrice: ['ACME', 'LUNA'] });

    const warning = await screen.findByText('2 aktiva výběru nemají cenu.');
    expect(warning.parentElement?.textContent).toContain('ACME, LUNA');
  });

  it('compares with S&P 500 and MSCI World by default', async () => {
    await setup();
    const request = await respond();

    expect(request.params.getAll('benchmarks')).toEqual(['Sp500', 'MsciWorld']);
    const chips = screen.getByRole('group', { name: 'Benchmarky' });
    expect(within(chips).getByRole('button', { name: 'S&P 500' }).getAttribute('aria-pressed')).toBe('true');
    expect(within(chips).getByRole('button', { name: 'Bitcoin' }).getAttribute('aria-pressed')).toBe('false');
  });

  it('takes the benchmarks from the address', async () => {
    await setup('/?benchmarks=bitcoin,inflation');
    const request = await respond(comparison([]));

    expect(request.params.getAll('benchmarks')).toEqual(['Bitcoin', 'CzechInflation']);
  });

  it('writes a chosen benchmark to the address and asks again', async () => {
    await setup();
    await respond();

    await userEvent.click(screen.getByRole('button', { name: 'Bitcoin' }));

    expect((await respond()).params.getAll('benchmarks')).toEqual(['Sp500', 'MsciWorld', 'Bitcoin']);
    expect(TestBed.inject(Router).url).toBe('/?benchmarks=sp500,world,bitcoin');
  });

  it('refuses a fourth benchmark', async () => {
    await setup('/?benchmarks=sp500,world,bitcoin');
    await respond();

    const savings = screen.getByRole('button', { name: 'Spořicí účet' });
    expect(savings.getAttribute('aria-disabled')).toBe('true');
    await userEvent.click(savings);

    expect(TestBed.inject(Router).url).toBe('/?benchmarks=sp500,world,bitcoin');
    http.expectNone((request) => request.url === '/api/benchmark-comparison');
  });

  it('says from when a benchmark without a comparison has data', async () => {
    await setup('/?benchmarks=sp500,acwi');
    await respond(
      comparison([
        { benchmark: 'Sp500', firstDay: '2015-01-02', lastDay: '2026-12-16', result: result() },
        { benchmark: 'MsciAcwi', firstDay: '2026-03-02', lastDay: '2026-12-16', result: null },
      ]),
    );

    const table = await screen.findByRole('table', { name: 'Srovnání za období' });
    const acwi = within(table).getByRole('rowheader', { name: /MSCI ACWI/ });
    expect(acwi.textContent).toContain('data od 2. 3. 2026');
  });

  it('leaves a benchmark without a comparison out of the charts', async () => {
    await setup('/?benchmarks=sp500,acwi');
    await respond(
      comparison([
        { benchmark: 'Sp500', result: result() },
        { benchmark: 'MsciAcwi', firstDay: null, result: null },
      ]),
    );

    const [returns] = await screen.findAllByRole('list', { name: 'Legenda' });
    const items = within(returns).getAllByRole('listitem');
    expect(items).toHaveLength(2);
    expect(items[1]?.textContent).toContain('S&P 500');
  });
});

describe('comparisonRows', () => {
  it('puts the selection first, then the benchmarks from the highest return, one without data last', () => {
    const rows = comparisonRows(
      comparison([
        { benchmark: 'MsciWorld', result: result({ return: 0.05 }) },
        { benchmark: 'Bitcoin', firstDay: null, result: null },
        { benchmark: 'Sp500', result: result({ return: 0.2 }) },
      ]),
      '1 portfolio',
    );

    expect(rows.map((row) => row.key)).toEqual(['selection', 'sp500', 'world', 'bitcoin']);
    expect(rows[3]?.note).toBe('zatím bez dat');
  });

  it('shows the annual differences once the period is longer than a year', () => {
    const item = comparison([
      { benchmark: 'Sp500', result: result({ returnDifferenceAnnual: 0.01, moneyWeightedReturnAnnual: 0.07 }) },
    ]);
    item.period = { ...item.period, timeWeightedReturnAnnual: 0.08, moneyWeightedReturnAnnual: 0.09 };

    const [selection, sp500] = comparisonRows(item, '1 portfolio');

    expect(selection.figures?.moneyWeighted).toBe(0.09);
    expect(sp500.figures?.difference).toBe(0.01);
    expect(sp500.figures?.moneyWeighted).toBe(0.07);
  });
});
