import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, input } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, ProjectionBasisItem, ProjectionItem, ProjectionMonthItem } from '../../api/generated/model';
import { daysBetween } from '../../investments/period';
import { addMonths, pragueDay } from '../../ui/calendar/day';
import { formatMoney } from '../../ui/format';
import { ChartSeries, LineChart } from '../../ui/line-chart/line-chart';
import { lastDayOf } from '../../ui/month-calendar/months';
import { Projection, formatMonths } from './projection';

/** Stands in for the chart, which needs a canvas. */
@Component({ selector: 'app-line-chart', template: '' })
class ChartStub {
  readonly label = input<string>();
  readonly days = input<unknown>();
  readonly series = input<readonly ChartSeries[]>([]);
  readonly spread = input<unknown>();
  readonly mark = input<unknown>();
  readonly formatAxis = input<unknown>();
  readonly formatDay = input<unknown>();
  readonly tooltip = input<unknown>();
  readonly amounts = input<unknown>();
}

const classic: AccountItem = {
  id: '0193a000-0000-7000-8000-000000000001',
  platform: 'Portu',
  name: 'Klasický',
  portfolios: [
    { id: '0193a000-0000-7000-8000-000000000101', name: 'Akciové' },
    { id: '0193a000-0000-7000-8000-000000000102', name: 'Dluhopisové' },
  ],
};

const today = pragueDay(new Date());
const tenYears = lastDayOf(addMonths(today, 120));

const basis: ProjectionBasisItem = {
  from: '2024-01-01',
  to: '2026-10-31',
  months: 34,
  shortHistory: false,
  annualReturn: 0.065,
  annualVolatility: 0.127,
  priorAnnualReturn: 0.07,
  priorAnnualVolatility: 0.16,
  historyWeight: 0.221,
  expectedAnnualReturn: 0.0689,
  averageMonthlyDeposit: 30_000,
  depositTrendAnnual: 4_000,
};

function month(day: string, realistic: number): ProjectionMonthItem {
  return {
    day,
    deposit: 30_000,
    invested: 400_000,
    pessimistic: { value: realistic - 100_000, profit: realistic - 500_000 },
    realistic: { value: realistic, profit: realistic - 400_000 },
    optimistic: { value: realistic + 100_000, profit: realistic - 300_000 },
    lossProbability: 0.06,
  };
}

function projection(changes: Partial<ProjectionItem> = {}): ProjectionItem {
  return {
    history: [
      { day: '2024-01-31', value: 100_000, invested: 100_000 },
      { day: today, value: 380_000, invested: 340_000 },
    ],
    months: [month('2027-12-31', 450_000), month(tenYears, 1_234_567)],
    basis,
    assetsWithoutPrice: [],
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

function respond(body: ProjectionItem = projection()): Promise<TestRequest['request']> {
  return waitFor(() => {
    TestBed.tick();
    const request = live('/api/projection');
    request.flush(body);
    return request.request;
  });
}

async function setup(address = '/') {
  await render(Projection, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    configureTestBed: (testBed) => {
      testBed.overrideComponent(Projection, { remove: { imports: [LineChart] }, add: { imports: [ChartStub] } });
    },
  });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
  (await waitFor(() => http.expectOne('/api/accounts'))).flush([classic]);
  (await waitFor(() => http.expectOne('/api/tags'))).flush([]);
}

describe('Projection', () => {
  it('renders', async () => {
    await setup();
    await respond();

    expect(screen.getByRole('heading', { level: 1, name: 'Projekce' })).toBeTruthy();
    expect(await screen.findByRole('table', { name: 'Po letech' })).toBeTruthy();
  });

  it('asks for ten years from the first transaction with the average deposits by default', async () => {
    await setup();
    const request = await respond();

    expect(request.params.get('to')).toBe(tenYears);
    expect(request.params.has('from')).toBe(false);
    expect(request.params.get('deposits')).toBe('Average');
    expect(request.params.get('model')).toBe('Anchored');
    expect(request.params.has('portfolioIds')).toBe(false);
  });

  it('writes the deposits to the address and asks again', async () => {
    await setup();
    await respond();

    await userEvent.click(await screen.findByRole('button', { name: 'Jako dosud · trend' }));

    expect((await respond()).params.get('deposits')).toBe('Trend');
    expect(TestBed.inject(Router).url).toBe('/?deposits=trend');
  });

  it('writes the history model to the address, asks again and leaves out the facts of the anchor', async () => {
    await setup();
    await respond();
    expect(await screen.findAllByText('Dlouhodobý předpoklad')).not.toHaveLength(0);

    await userEvent.click(await screen.findByRole('button', { name: 'Jen historie' }));

    expect((await respond()).params.get('model')).toBe('History');
    expect(TestBed.inject(Router).url).toBe('/?model=history');
    await waitFor(() => {
      expect(screen.queryAllByText('Dlouhodobý předpoklad')).toHaveLength(0);
    });
  });

  it('writes the prior model to the address and asks again', async () => {
    await setup();
    await respond();

    await userEvent.click(await screen.findByRole('button', { name: 'Jen předpoklad' }));

    expect((await respond()).params.get('model')).toBe('Prior');
    expect(TestBed.inject(Router).url).toBe('/?model=prior');
  });

  it('warns about what the selection holds without a price', async () => {
    await setup();
    await respond(projection({ assetsWithoutPrice: ['LUNA'] }));

    const warning = await screen.findByText('1 aktivum výběru nemá cenu.');
    expect(warning.parentElement?.textContent).toContain('LUNA');
  });

  it('warns about a short history', async () => {
    await setup();
    await respond(projection({ basis: { ...basis, months: 4, shortHistory: true } }));

    expect((await screen.findByText(/krátkého období/)).textContent.replace(/\s+/g, ' ')).toContain(
      'Historie má jen 4 měsíce.',
    );
  });

  it('does not warn about a short history the prior alone leaves out', async () => {
    await setup('/?model=prior');
    await respond(projection({ basis: { ...basis, months: 4, shortHistory: true } }));

    expect(await screen.findByRole('table', { name: 'Po letech' })).toBeTruthy();
    expect(screen.queryByText(/krátkého období/)).toBeNull();
  });

  it('says the history is too short without a basis', async () => {
    await setup();
    await respond(projection({ months: [], basis: null }));

    expect(await screen.findByText(/Projekce potřebuje aspoň 2 celé měsíce historie/)).toBeTruthy();
    expect(screen.queryByRole('table', { name: 'Po letech' })).toBeNull();
  });

  it('shows the trend deposit of a whole month when the range has only a part of the next one', async () => {
    const end = lastDayOf(today) === today ? lastDayOf(addMonths(today, 1)) : lastDayOf(today);
    const share = daysBetween(today, end) / Number(end.slice(8));
    await setup(`/?horizon=custom&until=${end}&deposits=trend`);
    await respond(projection({ months: [{ ...month(end, 450_000), deposit: 30_000 * share }] }));

    expect((await screen.findByText(/měsíčně, ročně/)).textContent).toContain(formatMoney(30_000));
  });

  it('forgets the first month of the previous selection', async () => {
    await setup();
    await respond();
    expect(await screen.findByDisplayValue('1. 1. 2024')).toBeTruthy();
    await TestBed.inject(Router).navigateByUrl(
      `/?portfolios=${classic.portfolios[0].id}&horizon=custom&since=2025-06-01&until=${tenYears}`,
    );
    await respond(projection({ history: [{ day: '2025-06-01', value: 100_000, invested: 100_000 }] }));

    await userEvent.click(await screen.findByRole('button', { name: 'Vybrat období v kalendáři' }));
    while (!screen.queryByRole('button', { name: 'prosinec 2023', hidden: true })) {
      await userEvent.click(screen.getByRole('button', { name: 'O rok zpět', hidden: true }));
    }

    expect(screen.getByRole('button', { name: 'prosinec 2023', hidden: true })).toHaveProperty('disabled', false);
  });

  it('offers no whole year or month, which would not span today', async () => {
    await setup(`/?horizon=custom&since=2024-01-01&until=${tenYears}`);
    await respond();

    await userEvent.click(await screen.findByRole('button', { name: 'Vybrat období v kalendáři' }));
    expect(screen.queryByRole('button', { name: /^Vybrat celý rok/, hidden: true })).toBeNull();
    await userEvent.click(screen.getByRole('button', { name: 'Dny', hidden: true }));
    expect(screen.queryByRole('button', { name: /^Vybrat celý měsíc/, hidden: true })).toBeNull();
  });

  it('asks nothing for a custom start that is not a day and says why', async () => {
    await setup(`/?horizon=custom&until=${tenYears}`);
    await respond();

    await userEvent.type(screen.getByRole('textbox', { name: 'Od' }), '{Control>}a{/Control}31. 2. 2024{Enter}');
    await userEvent.tab();

    expect(await screen.findByText('Zadejte začátek od 1. 1. 2000 nejpozději dnes.')).toBeTruthy();
    http.expectNone((request) => request.url === '/api/projection');
  });

  it('asks nothing for a custom range that ends today and says why', async () => {
    await setup(`/?horizon=custom&since=2024-01-01&until=${today}`);

    expect(await screen.findByText('Konec období musí být po dnešku.')).toBeTruthy();
    TestBed.tick();
    expect(http.match((request) => request.url === '/api/projection').filter((request) => !request.cancelled)).toEqual(
      [],
    );
  });
});

describe('formatMonths', () => {
  it('counts years and months in Czech', () => {
    expect(formatMonths(4)).toBe('4 měsíce');
    expect(formatMonths(12)).toBe('1 rok');
    expect(formatMonths(57)).toBe('4 roky 9 měsíců');
    expect(formatMonths(61)).toBe('5 let 1 měsíc');
  });
});
