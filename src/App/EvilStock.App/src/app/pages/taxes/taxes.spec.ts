import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type { TaxReportItem, TaxSectionItem } from '../../api/generated/model';
import { Taxes } from './taxes';

function section(category: 'Securities' | 'Crypto', changes: Partial<TaxSectionItem> = {}): TaxSectionItem {
  return {
    category,
    income: 0,
    limitIncome: 0,
    limit: 100_000,
    withinLimit: true,
    exempt: 0,
    taxableIncome: 0,
    expenses: 0,
    claimableExpenses: 0,
    unclaimedLoss: 0,
    base: 0,
    tax: 0,
    sales: [],
    ...changes,
  };
}

function report(changes: Partial<TaxReportItem> = {}): TaxReportItem {
  return {
    years: [2026, 2025],
    year: 2026,
    yearOpen: true,
    rate: 'Uniform',
    taxRate: 23,
    rateOptions: [
      { kind: 'Daily', available: true, provisional: false, estimate: 3_100, better: false },
      { kind: 'Uniform', available: true, provisional: true, estimate: 2_900, better: true },
    ],
    securities: section('Securities', {
      income: 160_000,
      limitIncome: 160_000,
      withinLimit: false,
      exempt: 40_000,
      taxableIncome: 120_000,
      expenses: 107_000,
      base: 13_000,
      tax: 2_990,
      sales: [
        {
          transactionId: '0193a000-0000-7000-8000-000000000901',
          day: '2026-02-14',
          kind: 'Sale',
          assetKey: 'isin-IE0000000001',
          symbol: 'VWCE',
          name: 'Svět',
          accountId: '0193a000-0000-7000-8000-000000000001',
          accountName: 'Invest',
          platform: 'Trading212',
          portfolioId: '0193a000-0000-7000-8000-000000000101',
          quantity: 20,
          income: 60_000,
          cost: 44_000,
          fee: 0,
          result: 16_000,
          exemptIncome: 36_000,
          taxableIncome: 24_000,
          taxableExpenses: 19_000,
          heldDaysMin: 680,
          heldDaysMax: 1_500,
          status: 'PartlyExempt',
          lots: [
            { acquired: '2022-01-08', quantity: 12, cost: 25_000, heldDays: 1_500, exempt: true },
            { acquired: '2024-04-03', quantity: 8, heldDays: 680, exempt: false },
          ],
        },
      ],
    }),
    crypto: section('Crypto', { income: 20_000, limitIncome: 20_000, exempt: 20_000 }),
    foreign: { gross: 1_000, separateBase: 1_000, withheld: 150, credit: 150, tax: 150, toPay: 0, countries: [] },
    rewards: [],
    shares: { income: 0, tax: 0, grants: [] },
    filing: [
      { line: 'SecuritiesIncome', attachment: 2, row: 'D', value: 120_000 },
      { line: 'OtherIncome', attachment: 2, row: '207', value: 120_000 },
    ],
    warnings: [
      { kind: 'MissingLots', symbol: 'VWCE', accountName: 'Invest', day: '2026-02-14' },
      { kind: 'ProvisionalRate' },
    ],
    estimate: 2_900,
    ...changes,
  };
}

let http: HttpTestingController;

function respond(body: TaxReportItem = report()): Promise<TestRequest['request']> {
  return waitFor(() => {
    TestBed.tick();
    const requests = http
      .match((candidate) => candidate.url === '/api/tax-report')
      .filter((request) => !request.cancelled);
    expect(requests.length).toBeGreaterThan(0);
    for (const request of requests) request.flush(body);
    return requests[requests.length - 1].request;
  });
}

async function setup(address = '/') {
  const view = await render(Taxes, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
  TestBed.tick();
  return view;
}

describe('Taxes', () => {
  const rewards: TaxReportItem['rewards'] = [
    {
      kind: 'Staking',
      platforms: ['Revolut'],
      count: 4,
      income: 30_000,
      limit: 50_000,
      exempt: true,
      taxableIncome: 0,
      tax: 0,
    },
  ];

  it('renders the tiles, the warnings and the rows of the return', async () => {
    await setup();
    await respond();

    expect(screen.getByRole('heading', { level: 1, name: 'Daně' })).toBeTruthy();
    const rows = await screen.findByRole('table', { name: 'Do přiznání' });
    expect(within(rows).getByRole('rowheader', { name: 'Příloha 2 · ř. 207' })).toBeTruthy();
    expect(screen.getByRole('meter', { name: 'Limit cenných papírů' }).getAttribute('aria-valuenow')).toBe('100000');
    expect(screen.getByText(/VWCE · Invest · 14\. 2\. 2026/)).toBeTruthy();
  });

  it('sums the tax of the year from the base, rate and tax of each part', async () => {
    await setup();
    await respond(
      report({
        foreign: {
          gross: 10_050,
          separateBase: 10_000,
          withheld: 1_000,
          credit: 1_000,
          tax: 1_500,
          toPay: 500,
          countries: [],
        },
        shares: { income: 100_000, tax: 45_810, grants: [] },
        rewards: [{ ...rewards[0], exempt: false, income: 60_000, taxableIncome: 60_000, tax: 13_800 }],
        estimate: 63_100,
      }),
    );

    const parts = await screen.findByRole('table', { name: 'Z čeho se daň skládá' });
    const row = (name: string) => within(parts).getByRole('row', { name: new RegExp(name) });
    expect(row('Cenné papíry').textContent).toMatch(/13\s000\sKč.*23\s%.*2\s990\sKč/);
    expect(row('Odměny kryptoaktiv').textContent).toMatch(/60\s000\sKč.*13\s800\sKč/);
    expect(row('Dividendy a úroky').textContent).toMatch(
      /10\s000\sKč.*15\s%.*500\sKč.*1\s500\sKč − zápočet.*1\s000\sKč/,
    );
    expect(row('Zaměstnanecké akcie').textContent).toMatch(/100\s000\sKč.*45,81\s%.*45\s810\sKč/);
    expect(row('Celkem').textContent).toMatch(/63\s100\sKč/);
  });

  it('shows a taxable sale outside the limit even when the rest is within it', async () => {
    await setup();
    await respond(
      report({
        crypto: section('Crypto', {
          income: 130_000,
          limitIncome: 80_000,
          taxableIncome: 50_000,
          expenses: 2_000,
          base: 48_000,
          tax: 7_200,
        }),
      }),
    );

    expect(await screen.findAllByText('daň 23 % ze základu')).toHaveLength(2);
    expect(screen.queryByText('vše osvobozeno limitem, do přiznání nic')).toBeNull();
  });

  it('judges the limit from the sample amount as it shows', async () => {
    localStorage.setItem('evilstock.private-mode', 'sample');
    const random = vi.spyOn(Math, 'random').mockReturnValue(0.999999);
    try {
      await setup();
      await respond(report({ crypto: section('Crypto', { income: 80_000, limitIncome: 80_000, exempt: 80_000 }) }));

      expect(await screen.findAllByText('limit překročen')).toHaveLength(2);
      expect(screen.queryByText('vše osvobozeno limitem, do přiznání nic')).toBeNull();
    } finally {
      random.mockRestore();
      localStorage.clear();
    }
  });

  it('tells nothing of the limit while the amounts are blurred', async () => {
    localStorage.setItem('evilstock.private-mode', 'blur');
    try {
      await setup();
      await respond(report({ crypto: section('Crypto', { income: 80_000, limitIncome: 80_000, exempt: 80_000 }) }));

      expect(await screen.findAllByText('daň ze základu')).toHaveLength(2);
      expect(screen.getAllByRole('meter').map((meter) => meter.getAttribute('aria-valuenow'))).toEqual([null, null]);
    } finally {
      localStorage.clear();
    }
  });

  it('judges the limit of a reward from the sample amount as it shows', async () => {
    localStorage.setItem('evilstock.private-mode', 'sample');
    const random = vi.spyOn(Math, 'random').mockReturnValue(0.999999);
    try {
      await setup();
      await respond(report({ rewards }));

      const card = await screen.findByRole('table', { name: 'Odměny kryptoaktiv' });
      expect(within(card).getByText('Zdanitelné celé · limit překročen')).toBeTruthy();
    } finally {
      random.mockRestore();
      localStorage.clear();
    }
  });

  it('tells nothing of the limit of a reward while the amounts are blurred', async () => {
    localStorage.setItem('evilstock.private-mode', 'blur');
    try {
      await setup();
      await respond(report({ rewards }));

      const card = await screen.findByRole('table', { name: 'Odměny kryptoaktiv' });
      expect(within(card).queryByText(/limit překročen|Osvobozeno/)).toBeNull();
    } finally {
      localStorage.clear();
    }
  });

  it('shows the expenses that can be claimed and the loss that cannot', async () => {
    await setup();
    await respond(
      report({
        securities: section('Securities', {
          income: 8_339,
          taxableIncome: 8_339,
          expenses: 8_714,
          claimableExpenses: 8_339,
          unclaimedLoss: 375,
        }),
      }),
    );

    const tile = (await screen.findByText('Uplatnit lze do výše příjmů')).closest('dl');
    if (!tile) throw new Error('The claimable expenses are not in the tile.');
    expect(within(tile).getByText('Ztráta se neuplatní (§ 10 odst. 4)').nextElementSibling?.textContent).toContain(
      '375',
    );
  });

  it('opens a sale onto the lots it took', async () => {
    const user = userEvent.setup();
    await setup();
    await respond();

    const sales = await screen.findByRole('table', { name: 'Prodeje cenných papírů' });
    expect(within(sales).queryByText('neznámá')).toBeNull();
    await user.click(within(sales).getByRole('button', { name: 'Rozbalit dávky VWCE 14. 2. 2026' }));

    expect(within(sales).getByRole('rowheader', { name: 'dávka z 8. 1. 2022' })).toBeTruthy();
    expect(within(sales).getByText('neznámá')).toBeTruthy();
  });

  it('shows the limit left, a used up limit and the lots that pass the test soon', async () => {
    await setup();
    await respond(
      report({
        outlook: {
          securitiesLeft: 0,
          cryptoLeft: 80_000,
          lots: [
            {
              category: 'Securities',
              assetKey: 'isin-IE0000000001',
              symbol: 'VWCE',
              accountId: '0193a000-0000-7000-8000-000000000001',
              accountName: 'Invest',
              platform: 'Trading212',
              acquired: '2024-01-10',
              exemptFrom: '2027-01-11',
              quantity: 10,
              value: 6_000,
              cost: 2_000,
              gain: 4_000,
            },
          ],
          shares: [],
        },
      }),
    );

    expect(await screen.findByText('vyčerpán')).toBeTruthy();
    expect(screen.getByText('Kryptoaktiva letos do limitu')).toBeTruthy();
    const lots = screen.getByRole('table', { name: 'Dávky, které brzy splní časový test' });
    expect(within(lots).getByText('11. 1. 2027')).toBeTruthy();
  });

  it('lists the first ten lots that pass the test soon and all of them on request', async () => {
    const user = userEvent.setup();
    await setup();
    const lots = Array.from({ length: 12 }, (_, index) => ({
      category: 'Securities' as const,
      assetKey: 'isin-IE0000000001',
      symbol: 'VWCE',
      accountId: '0193a000-0000-7000-8000-000000000001',
      accountName: 'Invest',
      platform: 'Trading212' as const,
      acquired: `2024-01-${String(index + 10)}`,
      exemptFrom: `2027-01-${String(index + 11)}`,
      quantity: 1,
      value: 600,
      cost: 200,
      gain: 400,
    }));
    await respond(report({ outlook: { securitiesLeft: 0, cryptoLeft: 0, lots, shares: [] } }));

    const table = await screen.findByRole('table', { name: 'Dávky, které brzy splní časový test' });
    expect(within(table).getAllByRole('rowheader')).toHaveLength(10);
    expect(screen.getByText('Zobrazeno 10 z 12')).toBeTruthy();
    await user.click(screen.getByRole('button', { name: 'Zobrazit všechny' }));
    expect(within(table).getAllByRole('rowheader')).toHaveLength(12);
    expect(screen.queryByRole('button', { name: /Zobrazit všechny/ })).toBeNull();
  });

  it('shows only the grant of employee shares when none are held', async () => {
    await setup();
    const shares = {
      accountId: '0193a000-0000-7000-8000-000000000002',
      accountName: 'Acme',
      symbol: 'ACME',
      granted: 10_000,
      grantedQuantity: 10,
      grantRate: 0.45,
      grantTax: 4_500,
      held: 0,
      value: 0,
      saleTax: 0,
      net: 0,
      incomplete: false,
    };
    await respond(report({ outlook: { securitiesLeft: 0, cryptoLeft: 0, lots: [], shares: [shares] } }));

    expect(await screen.findByText(/Daň a pojistné z přidělení/)).toBeTruthy();
    expect(screen.queryByText('Dnes držíš')).toBeNull();
    expect(screen.queryByText('Čistá hodnota po dani')).toBeNull();
  });

  it('keeps a sale at a loss in the return', async () => {
    await setup();
    const loss = {
      income: 160_000,
      withinLimit: false,
      taxableIncome: 120_000,
      expenses: 180_000,
      unclaimedLoss: 60_000,
    };
    await respond(report({ securities: section('Securities', loss) }));

    expect(await screen.findByText('základ nula kvůli ztrátě, prodeje do přiznání patří')).toBeTruthy();
  });

  it('asks for the year and the tax rate chosen and keeps them in the address', async () => {
    const user = userEvent.setup();
    await setup('/?year=2026');
    const first = await respond();
    expect(first.params.get('year')).toBe('2026');

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Sazba daně' }), '15');
    const lower = await respond(report({ taxRate: 15 }));
    expect(lower.params.get('taxRate')).toBe('15');
    expect(TestBed.inject(Router).url).toBe('/?year=2026&taxRate=15');
  });

  it.each([
    ['the other kind', /Denní kurz ČNB/, 'Daily'],
    ['the preselected kind', /Jednotný kurz/, 'Uniform'],
  ])('remembers %s for the year and calculates the report again', async (_, name, kind) => {
    const user = userEvent.setup();
    await setup();
    await respond();

    await user.click(await screen.findByRole('button', { name }));
    const save = http.expectOne('/api/tax-report/2026/rate');
    expect(save.request.method).toBe('PUT');
    expect(save.request.body).toEqual({ kind });
    save.flush(null);

    const again = await respond();
    expect(again.params.has('rate')).toBe(false);
  });

  it('leads to the allocation year whose rate is not chosen', async () => {
    await setup('/?year=2026');
    await respond(report({ warnings: [{ kind: 'UnchosenGrantRate', symbol: 'ACME', year: 2025 }] }));

    const link = await screen.findByRole('link', { name: 'Zvolit kurz' });
    expect(link.getAttribute('href')).toBe('/taxes?year=2025');
    expect(screen.getByText('ACME · přidělení 2025')).toBeTruthy();
  });

  it('downloads the report shown at its year, rate and tax rate', async () => {
    const user = userEvent.setup();
    await setup();
    await respond(report({ rate: 'Daily', taxRate: 15 }));

    // The menu of a desktop comes before the button of a phone.
    await user.click((await screen.findAllByRole('button', { name: 'Exportovat' }))[0]);
    const menu = await screen.findByRole('dialog', { name: 'Exportovat' });
    await user.click(within(menu).getByRole('button', { name: 'Stáhnout Excel' }));
    const request = http.expectOne((candidate) => candidate.url === '/api/tax-report/export').request;

    expect(request.params.get('year')).toBe('2026');
    expect(request.params.get('rate')).toBe('Daily');
    expect(request.params.get('taxRate')).toBe('15');
    expect(request.params.get('format')).toBe('Xlsx');
    expect(request.responseType).toBe('blob');
  });

  it('keeps the last report and its controls when a recalculation fails', async () => {
    const user = userEvent.setup();
    await setup();
    await respond();

    await user.selectOptions(await screen.findByRole('combobox', { name: 'Rok' }), '2025');
    await waitFor(() => {
      TestBed.tick();
      const request = http.expectOne((candidate) => candidate.url === '/api/tax-report');
      request.flush({ title: 'Failed' }, { status: 500, statusText: 'Server Error' });
    });

    expect(await screen.findByText(/Daně se nepodařilo přepočítat/)).toBeTruthy();
    expect(screen.getByRole('combobox', { name: 'Rok' })).toBeTruthy();
  });

  it('offers the current year when the year of the address fails', async () => {
    const user = userEvent.setup();
    await setup('/?year=2030');
    await waitFor(() => {
      TestBed.tick();
      const requests = http
        .match((candidate) => candidate.url === '/api/tax-report')
        .filter((request) => !request.cancelled);
      expect(requests.length).toBeGreaterThan(0);
      for (const request of requests) request.flush({ title: 'Invalid' }, { status: 400, statusText: 'Bad Request' });
    });

    await user.click(await screen.findByRole('button', { name: 'Aktuální rok' }));
    await respond();
    expect(TestBed.inject(Router).url).toBe('/');
  });
});
