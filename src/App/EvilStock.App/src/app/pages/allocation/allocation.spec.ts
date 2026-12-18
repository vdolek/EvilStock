import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { AccountItem, AllocationItem, AllocationPartItem, TagItem } from '../../api/generated/model';
import { Component, input, output } from '@angular/core';
import { ChartSeries, LineChart } from '../../ui/line-chart/line-chart';
import { Allocation } from './allocation';
import { HistoryCard } from './history-card';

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
  readonly max = input<unknown>();
  readonly selectable = input<unknown>();
  readonly highlighted = input<string>();
  readonly hoverSeries = output<string | undefined>();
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

const stocks: TagItem = { id: 't1', name: 'Akcie', portfolioIds: ['0193a000-0000-7000-8000-000000000101'] };

function allocation(parts: AllocationPartItem[], total = 1000): AllocationItem {
  return {
    from: '2026-01-02',
    to: '2026-12-16',
    total,
    parts,
    days: ['2026-01-02', '2026-12-16'],
    totals: [1000, total],
    assetsWithoutPrice: [],
  };
}

const kinds = allocation([
  { key: 'Fund', kind: 'Fund', value: 750 },
  { key: 'Crypto', kind: 'Crypto', value: 250 },
]);

let http: HttpTestingController;

function respond(body: AllocationItem = kinds): Promise<TestRequest['request']> {
  return waitFor(() => {
    const request = http.expectOne((candidate) => candidate.url === '/api/allocation');
    request.flush(body);
    return request.request;
  });
}

async function setup(address = '/', tags: TagItem[] = []) {
  const view = await render(Allocation, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    configureTestBed: (testBed) => {
      testBed.overrideComponent(HistoryCard, { remove: { imports: [LineChart] }, add: { imports: [ChartStub] } });
    },
  });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
  (await waitFor(() => http.expectOne('/api/accounts'))).flush([classic]);
  (await waitFor(() => http.expectOne('/api/tags'))).flush(tags);
  return view;
}

const history = allocation([
  { key: 'Fund', kind: 'Fund', value: 750, values: [500, 750] },
  { key: 'Crypto', kind: 'Crypto', value: 250, values: [500, 250] },
]);

describe('Allocation', () => {
  it('renders', async () => {
    await setup();
    await respond();

    expect(screen.getByRole('heading', { level: 1, name: 'Alokace' })).toBeTruthy();
    expect(await screen.findByRole('region', { name: 'Rozložení' })).toBeTruthy();
  });

  it('splits by the kind by default and links a kind to its filter of the Aktiva table', async () => {
    await setup('/?period=year');
    const request = await respond();

    expect(request.params.get('by')).toBe('Kind');
    const parts = await screen.findByRole('list', { name: 'Díly' });
    const fund = within(parts).getByRole('link', { name: /ETF a fondy/ });
    expect(fund.textContent).toMatch(/75,0\s%/);
    expect(fund.getAttribute('href')).toBe('/?period=year&table=assets&kinds=securities');
  });

  it('writes the split to the address and asks again', async () => {
    await setup();
    await respond();

    await userEvent.click(await screen.findByRole('button', { name: 'Aktivum' }));

    expect((await respond(allocation([]))).params.get('by')).toBe('Asset');
    expect(TestBed.inject(Router).url).toBe('/?by=asset');
    expect(await screen.findByText('Výběr nemá ke konci období žádnou hodnotu.')).toBeTruthy();
  });

  it('folds the parts past the eighth into Ostatní, which opens them', async () => {
    await setup('/?by=asset');
    const parts = Array.from({ length: 10 }, (_, index) => ({
      key: `Stock-S${String(index)}`,
      kind: 'Stock' as const,
      symbol: `S${String(index)}`,
      value: 100 - index,
    }));
    await respond(allocation(parts));

    const list = await screen.findByRole('list', { name: 'Díly' });
    expect(within(list).queryByRole('link', { name: /S9/ })).toBeNull();
    await userEvent.click(within(list).getByRole('button', { name: /Ostatní \(2\)/ }));

    expect(within(list).getByRole('link', { name: /S9/ }).getAttribute('href')).toBe('/assets/Stock-S9');
  });

  it('says which tags it shows and that they overlap', async () => {
    await setup('/?by=tag&mode=portfolios', [stocks]);
    await respond(
      allocation([
        { key: 't1', name: 'Akcie', portfolioIds: [classic.portfolios[0].id], value: 800 },
        { key: 't2', name: 'Dlouhodobé', portfolioIds: [classic.portfolios[0].id], value: 600 },
      ]),
    );

    const note = (await screen.findByText(/aspoň jedno vybrané portfolio/)).textContent.replace(/\s+/g, ' ');
    expect(note).toMatch(/součet podílů je 140,0\s%/);
  });

  it('switches the chart between shares and values in the address without asking again', async () => {
    await setup();
    await respond(history);
    const chart = await screen.findByRole('region', { name: 'Vývoj rozložení' });
    expect(within(chart).getByRole('list', { name: 'Legenda' }).textContent).toContain('ETF a fondy');

    await userEvent.click(within(chart).getByRole('button', { name: 'Hodnota v Kč' }));

    expect(TestBed.inject(Router).url).toBe('/?unit=value');
    http.expectNone((candidate) => candidate.url === '/api/allocation');
  });

  it('draws out the part under the pointer in the list, the donut and the chart alike', async () => {
    const view = await setup();
    await respond(history);
    const list = await screen.findByRole('list', { name: 'Díly' });
    await screen.findByRole('region', { name: 'Vývoj rozložení' });
    const chart = view.debugElement.query((node) => node.componentInstance instanceof ChartStub)
      .componentInstance as ChartStub;

    await userEvent.hover(within(list).getByRole('link', { name: /Krypto/ }));
    expect(chart.highlighted()).toBe('Crypto');

    await userEvent.unhover(within(list).getByRole('link', { name: /Krypto/ }));
    chart.hoverSeries.emit('Fund');
    view.fixture.detectChanges();
    const donut = (await screen.findByRole('region', { name: 'Rozložení' })).querySelector('.middle');
    expect(donut?.textContent).toMatch(/ETF a fondy\s*75,0\s%/);
  });
});
