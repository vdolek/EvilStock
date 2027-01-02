import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, input, output } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type {
  AssetHoldingItem,
  AssetPortfolioItem,
  InvestmentTagItem,
  TagItem,
  AccountItem,
  InvestmentHistoryItem,
  InvestmentPortfolioItem,
} from '../../api/generated/model';
import { ChartSeries, LineChart } from '../../ui/line-chart/line-chart';
import type { DayRange } from '../../ui/calendar/day';
import type { ChartMarkers } from '../../ui/line-chart/markers';
import { Overview } from './overview';
import { periodRange } from '../../investments/period';
import { pragueDay } from '../../ui/calendar/day';
import { ValueCard } from '../../investments/value-card/value-card';

/** Stands in for the chart, which needs a canvas. */
@Component({
  selector: 'app-line-chart',
  template: `<button type="button" (click)="selectRange.emit({ from: '2026-03-02', to: '2026-06-30' })">
      Vybrat úsek
    </button>
    <ul aria-label="Řady grafu">
      @for (line of series(); track line.name) {
        <li>{{ line.name }}: {{ line.values.join(' ') }}</li>
      }
    </ul>
    <ul [attr.aria-label]="markers()?.title(markers()?.items?.length ?? 0)">
      @for (marker of markers()?.items; track $index) {
        <li>{{ marker.index }} {{ marker.label }} {{ markers()?.formatAmount(marker.amount) }}</li>
      }
    </ul>`,
})
class ChartStub {
  readonly label = input<string>();
  readonly days = input<unknown>();
  readonly series = input<readonly ChartSeries[]>([]);
  readonly zeroLine = input<unknown>();
  readonly formatAxis = input<unknown>();
  readonly formatDay = input<unknown>();
  readonly tooltip = input<unknown>();
  readonly amounts = input<unknown>();
  readonly selectable = input<unknown>();
  readonly markers = input<ChartMarkers>();
  readonly columns = input<unknown>();
  readonly selectRange = output<DayRange>();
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

function assetPart(portfolioId: string, name: string, quantity: number): AssetPortfolioItem {
  return {
    portfolioId,
    name,
    platform: 'Portu',
    account: 'Klasický',
    quantity,
    value: quantity * 100,
    cost: quantity * 80,
    averageCost: 80,
    unrealized: quantity * 20,
    realized: 0,
    income: 0,
    profit: quantity * 20,
  };
}

function fund(symbol: string, portfolios: AssetPortfolioItem[], unrealized?: number): AssetHoldingItem {
  const quantity = portfolios.reduce((sum, item) => sum + item.quantity, 0);
  const gain = unrealized ?? quantity * 20;
  return {
    key: `fund-${symbol}`,
    name: `Fond ${symbol}`,
    symbol,
    kind: 'Fund',
    quantity,
    price: 100,
    value: quantity * 80 + gain,
    cost: quantity * 80,
    averageCost: 80,
    unrealized: gain,
    realized: 0,
    income: 0,
    profit: gain,
    totalProfit: gain,
    portfolios,
  };
}

function portfolio(name: string, dataAsOf: string | null): InvestmentPortfolioItem {
  return {
    portfolioId: name,
    name,
    platform: 'Portu',
    account: 'Klasický',
    value: 120_000,
    invested: 100_000,
    profit: 20_000,
    timeWeightedReturn: 0.2,
    timeWeightedReturnAnnual: null,
    dataAsOf,
  };
}

function history(changes: Partial<InvestmentHistoryItem> = {}): InvestmentHistoryItem {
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
    portfolios: [portfolio('Akciové', today)],
    tags: [],
    assetsWithoutPrice: [],
    stalePrices: [],
    priceJumps: [],
    inflows: [],
    outflows: [],
    unpairedTransfers: 0,
    pricesAsOf: null,
    ...changes,
  };
}

let http: HttpTestingController;

/** The one history request still open; a request the page dropped for a newer one does not count. */
function liveHistory(): TestRequest {
  TestBed.tick();
  const requests = http
    .match((candidate) => candidate.url === '/api/investment-history')
    .filter((request) => !request.cancelled);
  expect(requests).toHaveLength(1);
  return requests[0];
}

function historyRequest(): Promise<TestRequest['request']> {
  return waitFor(() => liveHistory().request);
}

async function respondHistory(body: InvestmentHistoryItem = history()): Promise<TestRequest['request']> {
  const request = await waitFor(() => liveHistory());
  request.flush(body);
  return request.request;
}

async function renderOverview(address = '/') {
  await render(Overview, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    configureTestBed: (testBed) => {
      testBed.overrideComponent(ValueCard, { remove: { imports: [LineChart] }, add: { imports: [ChartStub] } });
    },
  });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
}

async function setup(accounts: AccountItem[] = [classic], tags: TagItem[] = [], address = '/') {
  await renderOverview(address);
  const request = await waitFor(() => http.expectOne('/api/accounts'));
  request.flush(accounts);
  (await waitFor(() => http.expectOne('/api/tags'))).flush(tags);
}

describe('Overview', () => {
  it('renders', async () => {
    await setup();
    await respondHistory();

    expect(screen.getByRole('heading', { level: 1, name: 'Přehled investic' })).toBeTruthy();
    expect(await screen.findByRole('table', { name: 'Portfolia' })).toBeTruthy();
  });

  it('sorts the portfolios by value descending and by a clicked column', async () => {
    await setup();
    await respondHistory(
      history({
        portfolios: [
          { ...portfolio('Akciové', today), value: 50_000 },
          { ...portfolio('Dluhopisové', today), value: 90_000 },
        ],
      }),
    );
    const table = await screen.findByRole('table', { name: 'Portfolia' });
    const names = () =>
      within(table)
        .getAllByRole('rowheader')
        .map((cell) => cell.textContent.trim().split(/\s+/)[0]);

    expect(names()).toEqual(['Dluhopisové', 'Akciové']);
    await userEvent.click(within(table).getByRole('button', { name: 'Portfolio' }));
    expect(names()).toEqual(['Akciové', 'Dluhopisové']);
    await userEvent.click(within(table).getByRole('button', { name: 'Portfolio' }));
    expect(names()).toEqual(['Dluhopisové', 'Akciové']);
    expect(within(table).getByRole('columnheader', { name: 'Portfolio' }).getAttribute('aria-sort')).toBe('descending');
  });

  it('sorts the portfolios by the total profit over the invested amount, with none only where nothing stays invested', async () => {
    await setup();
    await respondHistory(
      history({
        portfolios: [
          { ...portfolio('Akciové', today), invested: 100_000, profit: 20_000 },
          { ...portfolio('Dluhopisové', today), invested: 50_000, profit: 25_000 },
          { ...portfolio('Vybrané', today), invested: 0, profit: 5_000 },
          { ...portfolio('Nulové', today), invested: 10_000, profit: 0 },
        ],
      }),
    );
    const table = await screen.findByRole('table', { name: 'Portfolia' });

    await userEvent.click(within(table).getByRole('button', { name: 'Zisk celkem %' }));

    const rows = within(table).getAllByRole('row').slice(1);
    expect(rows.map((row) => within(row).getByRole('rowheader').textContent.trim().split(/\s+/)[0])).toEqual([
      'Dluhopisové',
      'Akciové',
      'Nulové',
      'Vybrané',
    ]);
    expect(rows.map((row) => within(row).getAllByRole('cell')[4].textContent.replace(/\s+/g, ' ').trim())).toEqual([
      '+50,0 %',
      '+20,0 %',
      '0,0 %',
      '–',
    ]);
  });

  it('hides the empty portfolios until switched off and shows each share of the value', async () => {
    await setup();
    await respondHistory(
      history({
        portfolios: [
          { ...portfolio('Akciové', today), value: 90_000 },
          { ...portfolio('Dluhopisové', today), value: 30_000 },
          { ...portfolio('Prázdné', today), value: 0.2 },
        ],
      }),
    );
    const table = await screen.findByRole('table', { name: 'Portfolia' });
    const shares = () =>
      within(table)
        .getAllByRole('row')
        .slice(1)
        .map((row) => within(row).getAllByRole('cell')[1].textContent.replace(/\s+/g, ' ').trim());

    expect(shares()).toEqual(['75,0 %', '25,0 %']);
    expect(screen.getByRole('region', { name: 'Portfolia' }).textContent).toContain('2 z 3 vybraných portfolií');
    await userEvent.click(screen.getByRole('switch', { name: 'Skrýt prázdná (1)' }));
    expect(shares()).toEqual(['75,0 %', '25,0 %', '0,00017 %']);
    expect(screen.getByRole('region', { name: 'Portfolia' }).textContent).toContain('3 vybraná portfolia');
  });

  it('offers an upload without a single portfolio', async () => {
    await setup([]);

    expect(await screen.findByRole('link', { name: 'Otevřít Import' })).toBeTruthy();
  });

  it('asks for every portfolio with nothing checked and for the checked one at once after checking it', async () => {
    await setup();
    expect((await respondHistory()).params.has('portfolioIds')).toBe(false);
    expect(screen.getAllByText('Vše · 2 portfolia')[0]).toBeTruthy();

    const user = userEvent.setup();
    await user.click(screen.getByRole('button', { name: 'Rozbalit Portu' }));
    await user.click(screen.getByRole('checkbox', { name: 'Dluhopisové' }));

    const request = await historyRequest();
    expect(request.params.getAll('portfolioIds')).toEqual(['0193a000-0000-7000-8000-000000000102']);
    expect(screen.getByRole('checkbox', { name: 'Portu' })).toHaveProperty('indeterminate', true);
    expect(TestBed.inject(Router).url).toBe('/?mode=portfolios&portfolios=0193a000-0000-7000-8000-000000000102');
  });

  it('clears the checks with Zrušit filtr, which turns into Vybrat vše', async () => {
    await setup([classic], [], '/?portfolios=0193a000-0000-7000-8000-000000000101');
    expect((await respondHistory()).params.getAll('portfolioIds')).toEqual(['0193a000-0000-7000-8000-000000000101']);
    expect(screen.getAllByText('1 z 2 portfolií · Portu')[0]).toBeTruthy();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Zrušit filtr' }));

    expect((await respondHistory()).params.has('portfolioIds')).toBe(false);
    expect(screen.getByRole('button', { name: 'Vybrat vše' })).toBeTruthy();
    expect(screen.getByRole('checkbox', { name: 'Akciové' })).toHaveProperty('checked', false);
  });

  it('narrows the list by a search without changing the checks and offers to clear a search without a match', async () => {
    await setup([classic], [], '/?portfolios=0193a000-0000-7000-8000-000000000101');
    await respondHistory();
    const user = userEvent.setup();
    const search = screen.getByRole('searchbox', { name: 'Hledat portfolio nebo účet' });

    await user.type(search, 'DLUH');
    expect(screen.getByRole('checkbox', { name: 'Dluhopisové' })).toHaveProperty('checked', false);
    expect(screen.queryByRole('checkbox', { name: 'Akciové' })).toBeNull();
    expect(screen.getByRole('checkbox', { name: 'Portu' })).toHaveProperty('indeterminate', true);

    await user.type(search, 'xyz');
    expect(screen.getByText('Hledání „DLUHxyz“ nic nenašlo.')).toBeTruthy();
    await user.click(screen.getAllByRole('button', { name: 'Smazat hledání' })[1]);

    expect(screen.getByRole('checkbox', { name: 'Akciové' })).toHaveProperty('checked', true);
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  describe('by tags', () => {
    const shares: TagItem = {
      id: '0193a000-0000-7000-8000-000000000401',
      name: 'Akcie',
      portfolioIds: ['0193a000-0000-7000-8000-000000000101'],
    };
    const bonds: TagItem = {
      id: '0193a000-0000-7000-8000-000000000402',
      name: 'Dluhopisy',
      portfolioIds: ['0193a000-0000-7000-8000-000000000102'],
    };

    function tagRow(tagId: string | null, name: string | null, value: number): InvestmentTagItem {
      return {
        tagId,
        name,
        value,
        invested: value,
        profit: 0,
        timeWeightedReturn: 0,
        timeWeightedReturnAnnual: null,
        dataAsOf: today,
      };
    }

    it('starts with nothing checked, asking for every tag and the portfolios without one, sorted by value', async () => {
      await setup([classic], [shares]);
      const request = await respondHistory(history({ tags: [tagRow(shares.id, 'Akcie', 10), tagRow(null, null, 20)] }));
      expect(request.params.get('allTags')).toBe('true');
      expect(request.params.has('tagIds')).toBe(false);
      expect(request.params.has('portfolioIds')).toBe(false);

      const table = await screen.findByRole('table', { name: 'Štítky' });
      expect(
        within(table)
          .getAllByRole('rowheader')
          .map((cell) => cell.textContent.trim()),
      ).toEqual(['Bez štítku', 'Akcie']);
      expect(screen.getAllByText('Vše · 2 portfolia')[0]).toBeTruthy();
    });

    it('asks for the history of every tag once, before the tags and the accounts come', async () => {
      await renderOverview();
      (await waitFor(() => http.expectOne('/api/tags'))).flush([shares]);
      await new Promise((resolve) => setTimeout(resolve));
      (await waitFor(() => http.expectOne('/api/accounts'))).flush([classic]);

      expect((await historyRequest()).params.get('allTags')).toBe('true');
    });

    it('offers no untagged check when every portfolio has a tag', async () => {
      await setup([classic], [shares, bonds]);
      await respondHistory();

      const selection = screen.getByRole('region', { name: 'Výběr' });
      expect(within(selection).queryByRole('checkbox', { name: 'Bez štítku' })).toBeNull();
    });

    it('checks every tag and the portfolios without one with Vybrat vše', async () => {
      await setup([classic], [shares]);
      await respondHistory();

      await userEvent.setup().click(screen.getByRole('button', { name: 'Vybrat vše' }));

      expect(screen.getByRole('checkbox', { name: 'Akcie' })).toHaveProperty('checked', true);
      expect(screen.getByRole('checkbox', { name: 'Bez štítku' })).toHaveProperty('checked', true);
      expect(screen.getByRole('button', { name: 'Zrušit filtr' })).toBeTruthy();
    });

    it('offers no switch without a tag', async () => {
      await setup([classic], []);
      await respondHistory();

      expect(screen.queryByRole('group', { name: 'Vybírat podle' })).toBeNull();
    });

    it('applies a mode and checks chosen in the open sheet on confirming, asking for every portfolio unlisted', async () => {
      await setup([classic], [shares]);
      await respondHistory();
      const user = userEvent.setup();

      const opener = document.querySelector<HTMLButtonElement>('.selection-button');
      if (!opener) throw new Error('The selection opens from its button.');
      await user.click(opener);
      const sheet = screen.getByRole('dialog', { name: 'Výběr' });
      await user.click(within(sheet).getByRole('button', { name: 'Portfolia' }));
      await user.click(within(sheet).getByRole('checkbox', { name: 'Portu' }));
      http.expectNone((request) => request.url === '/api/investment-history');
      const apply = within(sheet).getAllByRole('button', { name: 'Použít', hidden: true }).at(-1);
      if (!apply) throw new Error('The sheet applies its draft.');
      await user.click(apply);

      const request = await respondHistory();
      expect(request.params.has('tagIds')).toBe(false);
      expect(request.params.has('portfolioIds')).toBe(false);
    });

    it('asks for the checked tags and counts a portfolio once', async () => {
      const both: TagItem = { ...bonds, portfolioIds: [...shares.portfolioIds, ...bonds.portfolioIds] };
      await setup([classic], [shares, both]);
      await respondHistory();

      await userEvent.setup().click(screen.getByRole('checkbox', { name: 'Dluhopisy' }));

      const request = await historyRequest();
      expect(request.params.getAll('tagIds')).toEqual([both.id]);
      expect(request.params.get('untagged')).toBe('false');
      expect(screen.getAllByText('1 z 2 štítků · 2 portfolia')[0]).toBeTruthy();
    });

    it('switches to portfolios and sorts by value again', async () => {
      await setup([classic], [shares]);
      await respondHistory();
      const user = userEvent.setup();
      await user.click(
        within(await screen.findByRole('table', { name: 'Štítky' })).getByRole('button', { name: 'Štítek' }),
      );

      await user.click(
        within(screen.getByRole('group', { name: 'Vybírat podle' })).getByRole('button', { name: 'Portfolia' }),
      );

      expect((await respondHistory()).params.has('tagIds')).toBe(false);
      const table = await screen.findByRole('table', { name: 'Portfolia' });
      expect(within(table).getByRole('columnheader', { name: 'Hodnota' }).getAttribute('aria-sort')).toBe('descending');
    });

    it('lists the portfolios of the checked tags without loading again', async () => {
      await setup([classic], [shares]);
      await respondHistory(history({ tags: [tagRow(shares.id, 'Akcie', 10)] }));

      await userEvent.click(
        within(await screen.findByRole('group', { name: 'Tabulka' })).getByRole('button', { name: 'Portfolia' }),
      );

      http.expectNone((request) => request.url === '/api/investment-history');
      expect(await screen.findByRole('table', { name: 'Portfolia' })).toBeTruthy();
      expect(TestBed.inject(Router).url).toBe('/?table=portfolios');
    });

    it('shows the tags after switching to them from an address with the portfolios of the tag mode', async () => {
      await setup([classic], [shares], '/?mode=portfolios&table=portfolios');
      await respondHistory();

      await userEvent.click(
        within(screen.getByRole('group', { name: 'Vybírat podle' })).getByRole('button', { name: 'Štítky' }),
      );

      await respondHistory(history({ tags: [tagRow(shares.id, 'Akcie', 10)] }));
      expect(await screen.findByRole('table', { name: 'Štítky' })).toBeTruthy();
      expect(TestBed.inject(Router).url).toBe('/');
    });
  });

  it('starts this year on the first of January of the end day', async () => {
    await setup();
    await respondHistory();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Letos' }));

    const request = await historyRequest();
    expect(request.params.get('from')).toBe(`${today.slice(0, 4)}-01-01`);
    expect(request.params.get('to')).toBe(today);
  });

  it('opens with the mode, checks and period the address names, skipping an unknown portfolio and a last day', async () => {
    await setup(
      [classic],
      [{ id: '0193a000-0000-7000-8000-000000000401', name: 'Akcie', portfolioIds: [] }],
      '/?mode=portfolios&portfolios=0193a000-0000-7000-8000-000000000102,gone&period=months3&to=2026-06-30',
    );

    const request = await historyRequest();
    expect(request.params.getAll('portfolioIds')).toEqual(['0193a000-0000-7000-8000-000000000102']);
    expect(request.params.get('from')).toBe(periodRange('months3', today, '').from);
    expect(request.params.get('to')).toBe(today);
    expect(screen.getAllByText('1 z 2 portfolií · Portu')[0]).toBeTruthy();
  });

  it('asks for a custom range the address names and drops its last day with another period', async () => {
    await setup([classic], [], '/?period=custom&from=2026-01-01&to=2026-06-30');
    const request = await respondHistory();
    expect(request.params.get('from')).toBe('2026-01-01');
    expect(request.params.get('to')).toBe('2026-06-30');

    await userEvent.setup().click(screen.getByRole('button', { name: 'Letos' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/?period=year');
    });
    expect((await historyRequest()).params.get('to')).toBe(today);
  });

  it('offers the field of the days only for a custom period', async () => {
    await setup();
    await respondHistory();
    expect(screen.queryByRole('textbox', { name: 'Od' })).toBeNull();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Vlastní' }));

    expect(await screen.findByRole('textbox', { name: 'Od' })).toBeTruthy();
    expect(screen.getByRole('textbox', { name: 'Do' })).toBeTruthy();
  });

  it('writes a chosen period to the address and leaves the default out', async () => {
    await setup();
    await respondHistory();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: '3 měsíce' }));
    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/?period=months3');
    });
    await user.click(screen.getByRole('button', { name: 'Od začátku' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/');
    });
  });

  it('switches the chart to the profit and the return of the period without loading again', async () => {
    await setup();
    const days = [
      { ...history().days[0], day: '2026-01-02', profit: 20_000, periodProfit: 10_000, timeWeightedReturn: 0.05 },
      { ...history().days[0], profit: 35_000, periodProfit: 25_000, timeWeightedReturn: 0.12 },
    ];
    await respondHistory(history({ days, period: { ...history().period, profit: 25_000, timeWeightedReturn: 0.12 } }));
    const user = userEvent.setup();
    const lines = () => within(screen.getByRole('list', { name: 'Řady grafu' })).getAllByRole('listitem');

    await user.click(await screen.findByRole('button', { name: 'Zisk' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/?chart=profit');
    });
    expect(lines().map((line) => line.textContent.trim())).toEqual(['Zisk: 10000 25000']);
    expect(within(screen.getByRole('region', { name: 'Vývoj' })).getByText('+25 000 Kč')).toBeTruthy();

    await user.click(screen.getByRole('button', { name: 'Výnos' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/?chart=return');
    });
    expect(lines().map((line) => line.textContent.trim())).toEqual(['Výnos: 0.05 0.12']);
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  it('switches the chart to the deposits and withdrawals by month with the average deposit', async () => {
    await setup();
    const period = { ...history().period, from: '2026-01-01', to: '2026-03-31' };
    const inflows = [
      { day: '2026-01-20', account: 'Klasický', portfolio: 'Akciové', amount: 1_500 },
      {
        day: '2026-02-03',
        account: 'Klasický',
        portfolio: 'Akciové',
        sourcePortfolioId: '0193a000-0000-7000-8000-000000000301',
        sourceAccount: 'Revolut',
        sourcePortfolio: 'Krypto',
        amount: 1_500,
      },
    ];
    const outflows = [
      {
        day: '2026-03-05',
        portfolioId: '0193a000-0000-7000-8000-000000000101',
        account: 'Klasický',
        portfolio: 'Akciové',
        amount: 400,
      },
    ];
    await respondHistory(history({ period, inflows, outflows }));
    const user = userEvent.setup();
    const lines = () => within(screen.getByRole('list', { name: 'Řady grafu' })).getAllByRole('listitem');

    await user.click(await screen.findByRole('button', { name: 'Vklady' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/?chart=deposits');
    });
    expect(lines().map((line) => line.textContent.trim())).toEqual([
      'Vklady: 1500 1500 0',
      'Výběry: 0 0 -400',
      'Průměrný vklad za měsíc: 1000',
    ]);
    expect(within(screen.getByRole('region', { name: 'Vývoj' })).getByText('3 000 Kč')).toBeTruthy();
  });

  it('adds back what left the selection in the period to the value chart when switched on', async () => {
    await setup();
    const days = [
      { ...history().days[0], day: '2026-01-02', value: 100_000, invested: 90_000, outflows: 0 },
      { ...history().days[0], value: 80_000, invested: 70_000, outflows: 30_000, investedOutflows: 25_000 },
    ];
    await respondHistory(history({ days }));
    const user = userEvent.setup();
    const lines = () =>
      within(screen.getByRole('list', { name: 'Řady grafu' }))
        .getAllByRole('listitem')
        .map((line) => line.textContent.trim());

    const card = within(await screen.findByRole('region', { name: 'Vývoj' }));
    expect(card.getByText('80 000 Kč')).toBeTruthy();

    await user.click(await screen.findByRole('switch', { name: 'Přičíst výběry' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/?outflows=added');
    });
    expect(lines()).toEqual([
      'Hodnota + výběry: 100000 110000',
      'Skutečná hodnota: 100000 80000',
      'Investováno + výběry: 90000 95000',
    ]);
    expect(card.getByText('110 000 Kč')).toBeTruthy();
    expect(card.queryByText('80 000 Kč')).toBeNull();
    await user.click(screen.getByRole('button', { name: 'Zisk' }));
    await waitFor(() => {
      expect(screen.queryByRole('switch', { name: 'Přičíst výběry' })).toBeNull();
    });
  });

  it('marks what left the selection under the value chart only', async () => {
    const crypto: AccountItem = {
      id: '0193a000-0000-7000-8000-000000000003',
      platform: 'Revolut',
      name: 'Krypto',
      portfolios: [{ id: '0193a000-0000-7000-8000-000000000301', name: 'DOT' }],
    };
    await setup([classic, crypto]);
    const days = [
      { ...history().days[0], day: '2026-01-02' },
      { ...history().days[0], day: '2026-01-05' },
    ];
    const outflows = [
      {
        day: '2026-01-02',
        portfolioId: '0193a000-0000-7000-8000-000000000101',
        account: 'Klasický',
        portfolio: 'Akciové',
        amount: 1_000,
      },
      {
        day: '2026-01-05',
        portfolioId: '0193a000-0000-7000-8000-000000000102',
        account: 'Klasický',
        portfolio: 'Dluhopisové',
        targetPortfolioId: '0193a000-0000-7000-8000-000000000301',
        targetAccount: 'Krypto',
        targetPortfolio: 'DOT',
        amount: 2_500,
      },
    ];
    await respondHistory(history({ days, outflows }));
    const marks = () =>
      within(screen.getByRole('list', { name: /výběr/ }))
        .queryAllByRole('listitem')
        .map((mark) => mark.textContent.trim().replace(/\s+/g, ' '));

    await waitFor(() => {
      expect(marks()).toEqual(['0 Portu · Akciové 1 000 Kč', '1 Převod na Revolut · Krypto 2 500 Kč']);
    });
    expect(screen.getByRole('list', { name: '2 výběry' })).toBeTruthy();
    await userEvent.click(screen.getByRole('button', { name: 'Zisk' }));
    await waitFor(() => {
      expect(marks()).toEqual([]);
    });
  });

  it('zooms into a range dragged in the chart and goes back to the period before', async () => {
    await setup([classic], [], '/?period=year');
    await respondHistory(history({ days: [...history().days, { ...history().days[0], day: '2026-06-30' }] }));
    await userEvent.click(await screen.findByRole('button', { name: 'Vybrat úsek' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/?period=custom&from=2026-03-02&to=2026-06-30');
    });
    await respondHistory();
    await userEvent.click(await screen.findByRole('button', { name: 'Zpět na letošek' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/?period=year');
    });
  });

  it('explains a weighted return in a tooltip that shows on focus and closes on Esc', async () => {
    await setup();
    await respondHistory();
    const help = await screen.findByRole('button', { name: 'Co je časově vážený výnos' });
    const tooltip = document.getElementById(help.getAttribute('aria-describedby') ?? '');

    help.focus();
    await waitFor(() => {
      expect(tooltip?.hidden).toBe(false);
    });
    await userEvent.setup().keyboard('{Escape}');

    await waitFor(() => {
      expect(tooltip?.hidden).toBe(true);
    });
  });

  it('keeps the last overview under a status while the next one loads', async () => {
    await setup();
    await respondHistory();
    await screen.findByRole('table', { name: 'Portfolia' });

    await userEvent.setup().click(screen.getByRole('button', { name: 'Letos' }));

    expect(await screen.findByText('Přepočítávám přehled…')).toBeTruthy();
    expect(screen.getByRole('table', { name: 'Portfolia' })).toBeTruthy();
    await respondHistory();
    await waitFor(() => {
      expect(screen.queryByText('Přepočítávám přehled…')).toBeNull();
    });
  });

  it('refuses a custom period that starts after it ends and keeps the last overview', async () => {
    await setup();
    await respondHistory();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Vlastní' }));
    await respondHistory();
    const from = screen.getByRole('textbox', { name: 'Od' });
    await user.clear(from);
    await user.type(from, '1. 1. 2099');
    await user.tab();

    const error = await screen.findByText('Den Od musí být nejpozději v den Do.');
    expect(from.getAttribute('aria-describedby')).toBe(error.closest('[id]')?.id);
    expect(screen.getByRole('table', { name: 'Portfolia' })).toBeTruthy();
    expect(screen.queryByText('Přepočítávám přehled…')).toBeNull();
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  it('starts a custom period where the period before it started', async () => {
    await setup();
    await respondHistory();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: '12 měsíců' }));
    const twelveMonths = await respondHistory();
    await user.click(screen.getByRole('button', { name: 'Vlastní' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe(`/?period=custom&from=${String(twelveMonths.params.get('from'))}`);
    });
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  it('opens the calendar of a custom period from the first transaction on months', async () => {
    await setup();
    await respondHistory();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Vlastní' }));
    await user.click(await screen.findByRole('button', { name: 'Vybrat období v kalendáři' }));

    expect(screen.getByRole('button', { name: 'Měsíce', hidden: true }).getAttribute('aria-pressed')).toBe('true');
  });

  it('keeps the months before today in the calendar of a selection without transactions', async () => {
    await setup();
    const empty = history().period;
    await respondHistory(history({ total: { ...empty, from: today, to: today } }));
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Vlastní' }));
    await user.click(await screen.findByRole('button', { name: 'Vybrat období v kalendáři' }));

    const january = `leden ${String(Number(today.slice(0, 4)) - 1)}`;
    expect(screen.getByRole('button', { name: january, hidden: true })).toHaveProperty('disabled', false);
  });

  it('says so when another download runs', async () => {
    await setup();
    await respondHistory();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout ceny' }));
    const download = await waitFor(() => http.expectOne({ method: 'POST', url: '/api/price-downloads' }));
    download.flush({ skipped: true, sources: [] });

    expect(await screen.findByText(/Právě běží jiné stažení/)).toBeTruthy();
  });

  it('points the unpaired transfers to Přesuny', async () => {
    await setup();
    await respondHistory(history({ unpairedTransfers: 3 }));

    expect(await screen.findByText('3 nespárované přesuny ve výběru.')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Do Přesunů' }).getAttribute('href')).toBe('/import/transfers');
  });

  it('moves the period to the new day when the page is shown after midnight', async () => {
    vi.useFakeTimers({ toFake: ['Date'] });
    try {
      vi.setSystemTime(new Date('2026-12-15T10:00:00Z'));
      await setup();
      await respondHistory();

      vi.setSystemTime(new Date('2026-12-16T07:00:00Z'));
      document.dispatchEvent(new Event('visibilitychange'));

      expect((await historyRequest()).params.get('to')).toBe('2026-12-16');
    } finally {
      vi.useRealTimers();
    }
  });

  it('warns about an account whose data are more than seven days older than the day', async () => {
    await setup();
    await respondHistory(
      history({ portfolios: [portfolio('Akciové', '2000-01-03'), portfolio('Dluhopisové', '2000-01-03')] }),
    );

    expect(await screen.findAllByText('Portu má data jen k 3. 1. 2000.')).toHaveLength(1);
    expect(screen.getByRole('link', { name: 'Do Importu' }).getAttribute('href')).toBe('/import/portu');
  });

  it('judges the data of the overview shown against its last day while the range is invalid', async () => {
    await setup([classic], [], '/?period=custom&from=2026-01-02&to=2026-01-10');
    const period = { ...history().period, from: '2026-01-02', to: '2026-01-10' };
    await respondHistory(history({ period, total: period, portfolios: [portfolio('Akciové', '2026-01-08')] }));
    await screen.findByRole('table', { name: 'Portfolia' });
    const user = userEvent.setup();

    const to = screen.getByRole('textbox', { name: 'Do' });
    await user.clear(to);
    await user.type(to, '1. 1. 2099');
    await user.tab();

    expect(await screen.findByText('Zadejte den Do nejpozději dnes.')).toBeTruthy();
    expect(screen.queryByText(/má data jen k/)).toBeNull();
  });

  it('lists the assets without a price on showing them', async () => {
    await setup();
    await respondHistory(history({ assetsWithoutPrice: [{ symbol: 'XYZW', portfolio: 'Akciové' }] }));

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Zobrazit' }));

    expect(screen.getByText('XYZW v portfoliu Akciové')).toBeTruthy();
  });

  it('lists the held assets with an old price', async () => {
    await setup();
    await respondHistory(history({ stalePrices: [{ symbol: 'XYZW', day: '2026-12-01' }] }));

    expect(await screen.findByText('XYZW · cena z 1. 12. 2026')).toBeTruthy();
    expect(screen.getByText('1 aktivum nemá 7 dní novou cenu.')).toBeTruthy();
  });

  it('warns about a price jump with a link to the asset', async () => {
    await setup();
    await respondHistory(history({ priceJumps: [{ symbol: 'XYZW', assetKey: 'stock-XYZW', factor: 9.8 }] }));

    expect(await screen.findByText('Cena XYZW se od minula změnila 9,8×.')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Zkontrolovat' }).getAttribute('href')).toBe('/assets/stock-XYZW');
  });

  it('reloads the overview after downloading prices', async () => {
    await setup();
    await respondHistory();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout ceny' }));
    const download = await waitFor(() => http.expectOne({ method: 'POST', url: '/api/price-downloads' }));
    download.flush({ skipped: false, sources: [] });

    await respondHistory();
  });

  it('reloads the assets shown after downloading prices', async () => {
    await setup();
    await respondHistory();
    const user = userEvent.setup();
    await user.click(await screen.findByRole('button', { name: 'Aktiva' }));
    const holdings = { from: '2026-01-02', to: today, assets: [fund('VWCE', [assetPart('a', 'Akciové', 3)])] };
    (await waitFor(() => http.expectOne((candidate) => candidate.url === '/api/asset-holdings'))).flush(holdings);

    await user.click(screen.getByRole('button', { name: 'Stáhnout ceny' }));
    (await waitFor(() => http.expectOne({ method: 'POST', url: '/api/price-downloads' }))).flush({
      skipped: false,
      sources: [],
    });

    await respondHistory();
    (await waitFor(() => http.expectOne((candidate) => candidate.url === '/api/asset-holdings'))).flush(holdings);
  });

  it('reloads the overview once a download of imported data ends', async () => {
    await setup();
    await respondHistory();
    const state = await waitFor(() => http.expectOne('/api/price-downloads'));
    state.flush({ sources: [], intervalMinutes: 60, nextDownload: null, pending: true });

    expect(await screen.findByText(/Stahuji ceny nově nahraných transakcí/)).toBeTruthy();

    const poll = await waitFor(() => http.expectOne('/api/price-downloads'), { timeout: 4000 });
    poll.flush({ sources: [], intervalMinutes: 60, nextDownload: null, pending: false });

    await respondHistory();
    expect(screen.queryByText(/Stahuji ceny nově nahraných transakcí/)).toBeNull();
  }, 10_000);
  it('shows the assets on the switch, hides the sold ones until switched off and opens one into its portfolios', async () => {
    await setup();
    await respondHistory();
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Aktiva' }));
    const request = await waitFor(() => http.expectOne((candidate) => candidate.url === '/api/asset-holdings'));
    request.flush({
      from: '2026-01-02',
      to: today,
      assets: [
        fund('VWCE', [assetPart('a', 'Akciové', 3), assetPart('b', 'Dluhopisové', 2)]),
        fund('OLD', [assetPart('a', 'Akciové', 0)]),
      ],
    });

    const table = await screen.findByRole('table', { name: 'Aktiva' });
    expect(TestBed.inject(Router).url).toBe('/?table=assets');
    expect(within(table).queryByRole('rowheader', { name: /Fond OLD/ })).toBeNull();
    await user.click(screen.getByRole('switch', { name: 'Skrýt prodaná (1)' }));
    expect(within(table).getByRole('rowheader', { name: /Fond OLD/ })).toBeTruthy();

    await user.click(within(table).getByRole('button', { name: 'Rozbalit portfolia VWCE' }));
    expect(within(table).getByText('Portu · Dluhopisové')).toBeTruthy();
  });

  it('reads the asset kind filter from the address and writes the chosen kinds back', async () => {
    await setup([classic], [], '/?table=assets&kinds=crypto');
    await respondHistory();
    const request = await waitFor(() => http.expectOne((candidate) => candidate.url === '/api/asset-holdings'));
    request.flush({
      from: '2026-01-02',
      to: today,
      assets: [
        fund('VWCE', [assetPart('a', 'Akciové', 3)]),
        { ...fund('BTC', [assetPart('b', 'Dluhopisové', 1)]), kind: 'Crypto' },
      ],
    });

    const table = await screen.findByRole('table', { name: 'Aktiva' });
    expect(within(table).queryByRole('rowheader', { name: /Fond VWCE/ })).toBeNull();
    expect(within(table).getByRole('rowheader', { name: /Fond BTC/ })).toBeTruthy();

    const kinds = screen.getByRole('group', { name: 'Druh aktiva' });
    await userEvent.click(within(kinds).getByRole('button', { name: /Akcie a ETF/ }));
    expect(TestBed.inject(Router).url).toBe('/?table=assets&kinds=securities,crypto');
  });

  it('shows the assets of the address currencies and kinds and skips a currency no asset has', async () => {
    await setup([classic], [], '/?table=assets&kinds=securities&currencies=USD,JPY');
    await respondHistory();
    const request = await waitFor(() => http.expectOne((candidate) => candidate.url === '/api/asset-holdings'));
    request.flush({
      from: '2026-01-02',
      to: today,
      assets: [
        { ...fund('VWCE', [assetPart('a', 'Akciové', 3)]), currency: 'EUR' },
        { ...fund('VOO', [assetPart('a', 'Akciové', 2)]), currency: 'USD' },
        { ...fund('USD', [assetPart('a', 'Akciové', 5)]), kind: 'Currency', currency: 'USD' },
        { ...fund('BTC', [assetPart('b', 'Dluhopisové', 1)]), kind: 'Crypto', currency: 'Crypto' },
      ],
    });

    const table = await screen.findByRole('table', { name: 'Aktiva' });
    expect(
      within(table)
        .getAllByRole('rowheader')
        .map((cell) => cell.textContent),
    ).toEqual([expect.stringContaining('VOO')]);
    const currencies = screen.getByRole('group', { name: 'Měna' });
    expect(
      within(currencies)
        .getAllByRole('button')
        .map((button) => button.textContent.trim()),
    ).toEqual([
      expect.stringMatching(/^Vše/),
      expect.stringMatching(/^EUR/),
      expect.stringMatching(/^USD/),
      expect.stringMatching(/^Krypto/),
    ]);

    await userEvent.click(within(currencies).getByRole('button', { name: /Krypto/ }));
    expect(TestBed.inject(Router).url).toBe('/?table=assets&kinds=securities&currencies=USD,crypto');
  });

  it('sorts the assets by the unrealized profit over the cost of the pieces held', async () => {
    await setup();
    await respondHistory();
    await userEvent.click(await screen.findByRole('button', { name: 'Aktiva' }));
    const request = await waitFor(() => http.expectOne((candidate) => candidate.url === '/api/asset-holdings'));
    request.flush({
      from: '2026-01-02',
      to: today,
      assets: [fund('BIG', [assetPart('a', 'Akciové', 100)], 800), fund('SMALL', [assetPart('a', 'Akciové', 10)], 400)],
    });
    const table = await screen.findByRole('table', { name: 'Aktiva' });

    await userEvent.click(within(table).getByRole('button', { name: 'Nerealizovaný %' }));

    expect(
      within(table)
        .getAllByRole('link')
        .map((link) => link.textContent.trim()),
    ).toEqual(['SMALL', 'BIG']);
    expect(within(table).getByText('+50,0 %')).toBeTruthy();
  });
});
