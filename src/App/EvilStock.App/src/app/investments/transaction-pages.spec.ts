import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { GetTransactionsParams } from '../api/generated/model';
import { cacheInterceptor } from '../cache/cache.interceptor';
import { transactionPages } from './transaction-pages';

const rows = (...ids: string[]) => ids.map((id) => ({ transactionIds: [id] }));

async function answer(ids: string[], total = ids.length): Promise<void> {
  const controller = TestBed.inject(HttpTestingController);
  await vi.waitFor(() => {
    TestBed.tick();
    controller.expectOne((request) => request.url === '/api/transactions').flush({ items: rows(...ids), total });
  });
  await new Promise((resolve) => setTimeout(resolve));
}

function open() {
  const query = signal<GetTransactionsParams | undefined>({});
  const pages = TestBed.runInInjectionContext(() => transactionPages(query));
  const shown = () => pages.items().map((item) => item.transactionIds.join());
  return { pages, shown };
}

describe('transactionPages', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([cacheInterceptor])), provideHttpClientTesting()],
    });
  });

  it('shows the rows of the fresh answer that follows the stored one', async () => {
    const first = open();
    first.shown();
    await answer(['a', 'b']);
    expect(first.shown()).toEqual(['a', 'b']);

    const again = open();
    await vi.waitFor(() => {
      TestBed.tick();
      expect(again.shown(), 'the stored answer is shown at once').toEqual(['a', 'b']);
    });
    await answer(['new', 'a', 'b']);

    expect(again.shown(), 'the list matches its count after a download').toEqual(['new', 'a', 'b']);
  });

  it('appends the next page without a row twice', async () => {
    const { pages, shown } = open();
    const page = Array.from({ length: 50 }, (_, index) => String(index));
    shown();
    await answer(page, 52);
    shown();

    pages.loadMore();
    await answer(['49', '50', '51'], 52);

    expect(shown()).toEqual([...page, '50', '51']);
  });
});
