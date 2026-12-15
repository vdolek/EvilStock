import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, input, output } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import type {
  InvestmentTagItem,
  TagItem,
  AccountItem,
  ExchangeCandidateItem,
  InvestmentHistoryItem,
  InvestmentPortfolioItem,
  OpenTransferItem,
} from '../../api/generated/model';
import { LineChart } from '../../ui/line-chart/line-chart';
import type { DayRange } from '../../ui/line-chart/range';
import { Overview } from './overview';
import { pragueDay } from './period';
import { ValueCard } from './value-card';

/** Stands in for the chart, which needs a canvas. */
@Component({
  selector: 'app-line-chart',
  template: `<button type="button" (click)="selectRange.emit({ from: '2026-03-02', to: '2026-06-30' })">
    Vybrat úsek
  </button>`,
})
class ChartStub {
  readonly label = input<string>();
  readonly days = input<unknown>();
  readonly series = input<unknown>();
  readonly formatAxis = input<unknown>();
  readonly formatDay = input<unknown>();
  readonly tooltip = input<unknown>();
  readonly amounts = input<unknown>();
  readonly selectable = input<unknown>();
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

/** Matches a transfer described in words across the spans that the private mode blurs. */
function transferText(text: string) {
  return (_: string, element: Element | null) =>
    element?.localName === 'app-transfer-text' && element.textContent.replace(/\s+/g, ' ').trim() === text;
}

function transferOut(symbol: string, exchangeCandidates: ExchangeCandidateItem[]): OpenTransferItem {
  return {
    transactionId: '0193a000-0000-7000-8000-000000000301',
    day: '2025-03-14',
    portfolio: 'Akciové',
    kind: 'TransferOut',
    symbol,
    quantity: 2.5,
    value: 1250,
    explorerUrl: null,
    counterparty: null,
    exchangeCandidates,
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
    days: [{ day: today, value: 120_000, deposits: 0, withdrawals: 0, invested: 100_000, profit: 20_000 }],
    period,
    total: period,
    portfolios: [portfolio('Akciové', today)],
    tags: [],
    assetsWithoutPrice: [],
    unpairedTransfers: [],
    confirmedTransfers: [],
    pricesAsOf: null,
    ...changes,
  };
}

let http: HttpTestingController;

function historyRequest(): Promise<TestRequest['request']> {
  return waitFor(() => http.expectOne((request) => request.url === '/api/investment-history').request);
}

async function respondHistory(body: InvestmentHistoryItem = history()): Promise<TestRequest['request']> {
  const request = await waitFor(() => http.expectOne((candidate) => candidate.url === '/api/investment-history'));
  request.flush(body);
  return request.request;
}

async function setup(accounts: AccountItem[] = [classic], tags: TagItem[] = [], address = '/') {
  await render(Overview, {
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    configureTestBed: (testBed) => {
      testBed.overrideComponent(ValueCard, { remove: { imports: [LineChart] }, add: { imports: [ChartStub] } });
    },
  });
  http = TestBed.inject(HttpTestingController);
  await TestBed.inject(Router).navigateByUrl(address);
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
    expect(screen.getByText('2 z 3 vybraných portfolií')).toBeTruthy();
    await userEvent.click(screen.getByRole('switch', { name: 'Skrýt prázdná (1)' }));
    expect(shares()).toEqual(['75,0 %', '25,0 %', '0,0 %']);
    expect(screen.getByText('3 vybraná portfolia')).toBeTruthy();
  });

  it('offers an upload without a single portfolio', async () => {
    await setup([]);

    expect(await screen.findByRole('link', { name: 'Nahrát soubor' })).toBeTruthy();
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  it('asks for every portfolio by default and for the checked ones after unchecking one', async () => {
    await setup();
    expect((await respondHistory()).params.has('portfolioIds')).toBe(false);

    const user = userEvent.setup();
    await user.click(screen.getByRole('button', { name: 'Všech 2 portfolií' }));
    const picker = screen.getByRole('dialog', { name: 'Výběr portfolií' });
    await user.click(within(picker).getByRole('checkbox', { name: 'Dluhopisové' }));
    expect(within(picker).getByRole('checkbox', { name: 'Klasický' })).toHaveProperty('indeterminate', true);
    http.expectNone((request) => request.url === '/api/investment-history');
    await user.click(within(picker).getByRole('button', { name: 'Použít' }));

    const request = await historyRequest();
    expect(request.params.getAll('portfolioIds')).toEqual(['0193a000-0000-7000-8000-000000000101']);
    expect(TestBed.inject(Router).url).toBe('/?mode=portfolios&portfolios=0193a000-0000-7000-8000-000000000101');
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

    it('starts by every tag and the portfolios without one, sorted by value', async () => {
      await setup([classic], [shares]);
      const request = await respondHistory(history({ tags: [tagRow(shares.id, 'Akcie', 10), tagRow(null, null, 20)] }));
      expect(request.params.getAll('tagIds')).toEqual([shares.id]);
      expect(request.params.get('untagged')).toBe('true');
      expect(request.params.has('portfolioIds')).toBe(false);

      const table = await screen.findByRole('table', { name: 'Štítky' });
      expect(
        within(table)
          .getAllByRole('rowheader')
          .map((cell) => cell.textContent.trim()),
      ).toEqual(['Bez štítku', 'Akcie']);
      expect(screen.getByText('Výběr: vše, 2 štítky, 2 portfolia.')).toBeTruthy();
    });

    it('offers no untagged check when every portfolio has a tag', async () => {
      await setup([classic], [shares, bonds]);
      await respondHistory();

      const selection = screen.getByRole('region', { name: 'Výběr' });
      expect(within(selection).queryByRole('checkbox', { name: 'Bez štítku' })).toBeNull();
    });

    it('offers no switch without a tag', async () => {
      await setup([classic], []);
      await respondHistory();

      expect(screen.queryByRole('group', { name: 'Vybírat podle' })).toBeNull();
    });

    it('applies a mode chosen in the open sheet on confirming', async () => {
      await setup([classic], [shares]);
      await respondHistory();
      const user = userEvent.setup();

      const opener = document.querySelector<HTMLButtonElement>('.selection-button');
      if (!opener) throw new Error('The selection opens from its button.');
      await user.click(opener);
      const sheet = screen.getByRole('dialog', { name: 'Výběr' });
      await user.click(within(sheet).getByRole('button', { name: 'Portfolia' }));
      http.expectNone((request) => request.url === '/api/investment-history');
      const apply = within(sheet).getAllByRole('button', { name: 'Použít', hidden: true }).at(-1);
      if (!apply) throw new Error('The sheet applies its draft.');
      await user.click(apply);

      expect((await respondHistory()).params.has('tagIds')).toBe(false);
    });

    it('asks for the checked tags and counts a portfolio once', async () => {
      const both: TagItem = { ...bonds, portfolioIds: [...shares.portfolioIds, ...bonds.portfolioIds] };
      await setup([classic], [shares, both]);
      await respondHistory();

      await userEvent.setup().click(screen.getByRole('button', { name: 'Akcie', pressed: true }));

      const request = await historyRequest();
      expect(request.params.getAll('tagIds')).toEqual([both.id]);
      expect(request.params.get('untagged')).toBe('false');
      expect(screen.getByText('Výběr: 1 z 2 štítků, 2 portfolia.')).toBeTruthy();
    });

    it('switches to portfolios and sorts by value again', async () => {
      await setup([classic], [shares]);
      await respondHistory();
      const user = userEvent.setup();
      await user.click(
        within(await screen.findByRole('table', { name: 'Štítky' })).getByRole('button', { name: 'Štítek' }),
      );

      await user.click(screen.getByRole('button', { name: 'Portfolia' }));

      expect((await respondHistory()).params.has('tagIds')).toBe(false);
      const table = await screen.findByRole('table', { name: 'Portfolia' });
      expect(within(table).getByRole('columnheader', { name: 'Hodnota' }).getAttribute('aria-sort')).toBe('descending');
    });
  });

  it('asks for nothing and prompts for a selection with nothing checked', async () => {
    await setup();
    await respondHistory();

    const user = userEvent.setup();
    await user.click(screen.getByRole('button', { name: 'Všech 2 portfolií' }));
    const picker = screen.getByRole('dialog', { name: 'Výběr portfolií' });
    await user.click(within(picker).getByRole('button', { name: 'Zrušit výběr' }));
    await user.click(within(picker).getByRole('button', { name: 'Použít' }));

    expect(await screen.findByText('Vyberte alespoň jedno portfolio.')).toBeTruthy();
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  it('starts this year on the first of January of the end day', async () => {
    await setup();
    await respondHistory();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Letos' }));

    const request = await historyRequest();
    expect(request.params.get('from')).toBe(`${today.slice(0, 4)}-01-01`);
    expect(request.params.get('to')).toBe(today);
  });

  it('opens with the mode, checks, period and day the address names, skipping an unknown portfolio', async () => {
    await setup(
      [classic],
      [{ id: '0193a000-0000-7000-8000-000000000401', name: 'Akcie', portfolioIds: [] }],
      '/?mode=portfolios&portfolios=0193a000-0000-7000-8000-000000000102,gone&period=months3&to=2026-06-30',
    );

    const request = await historyRequest();
    expect(request.params.getAll('portfolioIds')).toEqual(['0193a000-0000-7000-8000-000000000102']);
    expect(request.params.get('from')).toBe('2026-04-01');
    expect(request.params.get('to')).toBe('2026-06-30');
    expect(screen.getByRole('button', { name: '1 z 2 portfolií' })).toBeTruthy();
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

  it('zooms into a range dragged in the chart and goes back to the period before', async () => {
    await setup([classic], [], '/?period=year');
    await respondHistory(history({ days: [...history().days, { ...history().days[0], day: '2026-06-30' }] }));
    await userEvent.click(await screen.findByRole('button', { name: 'Vybrat úsek' }));

    await waitFor(() => {
      expect(TestBed.inject(Router).url).toBe('/?period=custom&from=2026-03-02&to=2026-06-30');
    });
    await respondHistory();
    await userEvent.click(await screen.findByRole('button', { name: 'Zpět' }));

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

  it('refuses a custom period that starts after it ends', async () => {
    await setup();
    await respondHistory();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Vlastní' }));
    await respondHistory();
    const from = screen.getByLabelText('Od');
    await user.clear(from);
    await user.type(from, '1. 1. 2099');
    from.dispatchEvent(new Event('change'));

    expect(await screen.findByText('Den Od musí být nejpozději v den Do.')).toBeTruthy();
    http.expectNone((request) => request.url === '/api/investment-history');
  });

  it('starts a custom period where the period before it started', async () => {
    await setup();
    await respondHistory();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: '12 měsíců' }));
    const twelveMonths = await respondHistory();
    await user.click(screen.getByRole('button', { name: 'Vlastní' }));

    expect((await historyRequest()).params.get('from')).toBe(twelveMonths.params.get('from'));
  });

  it('says so when another download runs', async () => {
    await setup();
    await respondHistory();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout ceny' }));
    const download = await waitFor(() => http.expectOne({ method: 'POST', url: '/api/price-downloads' }));
    download.flush({ skipped: true, sources: [] });

    expect(await screen.findByText(/Právě běží jiné stažení/)).toBeTruthy();
  });

  it('lists the unpaired transfers with their quantity, value and transaction on showing them', async () => {
    await setup();
    const explorerUrl = 'https://mempool.space/tx/ab12';
    await respondHistory(
      history({ unpairedTransfers: [{ ...transferOut('BTC', []), quantity: 0.00258111, explorerUrl }] }),
    );

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Zobrazit' }));

    expect(screen.getByText(transferText('14. 3. 2025 · Akciové · odchod 0,00258111 BTC · 1 250 Kč'))).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Transakce' })).toHaveProperty('href', explorerUrl);
  });

  it('confirms an unpaired transfer in as a deposit and reloads the history', async () => {
    await setup();
    const transferIn = { ...transferOut('BTC', []), kind: 'TransferIn' as const, portfolio: 'BTC' };
    await respondHistory(history({ unpairedTransfers: [transferIn] }));
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Zobrazit' }));
    await user.click(screen.getByRole('button', { name: 'Je to vklad' }));
    const http = TestBed.inject(HttpTestingController);
    const request = await waitFor(() =>
      http.expectOne({ method: 'PUT', url: `/api/transactions/${transferIn.transactionId}/confirmation` }),
    );
    request.flush(null, { status: 204, statusText: 'No Content' });
    await respondHistory(history({ confirmedTransfers: [{ ...transferIn, exchangedFor: null }] }));

    expect(await screen.findByText('1 potvrzený přesun.')).toBeTruthy();
  });

  it('pairs a transfer out with the chosen arrival of another coin as an exchange', async () => {
    await setup();
    const candidate = {
      transactionId: '0193a000-0000-7000-8000-000000000302',
      day: '2025-03-15',
      portfolio: 'BNB',
      symbol: 'BNB',
    };
    const sent = transferOut('XRP', [candidate]);
    await respondHistory(history({ unpairedTransfers: [sent] }));
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Zobrazit' }));
    await user.click(screen.getByRole('button', { name: 'Je to výměna' }));
    await user.click(screen.getByRole('button', { name: 'BNB · 15. 3. 2025' }));
    const http = TestBed.inject(HttpTestingController);
    const request = await waitFor(() =>
      http.expectOne({ method: 'PUT', url: `/api/transactions/${sent.transactionId}/exchange` }),
    );

    expect(request.request.body).toEqual({ transferInId: candidate.transactionId });
  });

  it('takes back a confirmed exchange and says so when it fails', async () => {
    await setup();
    const exchanged = { ...transferOut('XRP', []), value: null, exchangedFor: 'BNB' };
    await respondHistory(history({ confirmedTransfers: [exchanged] }));
    const user = userEvent.setup();

    const confirmed = await screen.findByRole('region', { name: 'Potvrzené přesuny' });
    await user.click(within(confirmed).getByRole('button', { name: 'Zobrazit' }));
    expect(
      within(confirmed).getByText(transferText('14. 3. 2025 · Akciové · odchod 2,5 XRP · výměna za BNB')),
    ).toBeTruthy();
    await user.click(within(confirmed).getByRole('button', { name: 'Vrátit' }));
    const http = TestBed.inject(HttpTestingController);
    const request = await waitFor(() =>
      http.expectOne({ method: 'DELETE', url: `/api/transactions/${exchanged.transactionId}/confirmation` }),
    );
    request.flush(null, { status: 500, statusText: 'Server Error' });

    expect(await within(confirmed).findByRole('alert')).toHaveProperty(
      'textContent',
      'Potvrzení se nepodařilo vrátit. Zkuste to znovu.',
    );
  });

  it('dates the value by the chosen day before today', async () => {
    await setup();
    await respondHistory();
    const day = screen.getByLabelText('Ke dni');

    await userEvent.setup().clear(day);
    await userEvent.setup().type(day, '5. 1. 2001');
    day.dispatchEvent(new Event('change'));
    await respondHistory();

    expect(await screen.findByText('Ke dni 5. 1. 2001')).toBeTruthy();
  });

  it('moves Ke dni to the new day when the page is shown after midnight', async () => {
    vi.useFakeTimers({ toFake: ['Date'] });
    try {
      vi.setSystemTime(new Date('2026-12-15T10:00:00Z'));
      await setup();
      await respondHistory();

      vi.setSystemTime(new Date('2026-12-16T07:00:00Z'));
      document.dispatchEvent(new Event('visibilitychange'));

      expect((await historyRequest()).params.get('to')).toBe('2026-12-16');
      expect(screen.getByLabelText<HTMLInputElement>('Ke dni').value).toBe('16. 12. 2026');
    } finally {
      vi.useRealTimers();
    }
  });

  it('warns about an account whose data are more than seven days older than the day', async () => {
    await setup();
    await respondHistory(
      history({ portfolios: [portfolio('Akciové', '2000-01-03'), portfolio('Dluhopisové', '2000-01-03')] }),
    );

    expect(await screen.findAllByText('Portu · Klasický má data jen k 3. 1. 2000.')).toHaveLength(1);
    expect(screen.getByRole('link', { name: 'Do Importu' }).getAttribute('href')).toBe('/import/portu');
  });

  it('lists the assets without a price on showing them', async () => {
    await setup();
    await respondHistory(history({ assetsWithoutPrice: [{ symbol: 'XYZW', portfolio: 'Akciové' }] }));

    await userEvent.setup().click(await screen.findByRole('button', { name: 'Zobrazit' }));

    expect(screen.getByText('XYZW v portfoliu Akciové')).toBeTruthy();
  });

  it('reloads the overview after downloading prices', async () => {
    await setup();
    await respondHistory();

    await userEvent.setup().click(screen.getByRole('button', { name: 'Stáhnout ceny' }));
    const download = await waitFor(() => http.expectOne({ method: 'POST', url: '/api/price-downloads' }));
    download.flush({ skipped: false, sources: [] });

    await respondHistory();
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
});
