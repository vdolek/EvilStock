import { Component, signal } from '@angular/core';
import { render, screen } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { keptPage } from './kept-page';
import { PagedList } from './paged-list';

interface Page {
  items: string[];
  total: number;
}

const pageOf = (page: number): Page => ({ items: [`Řádek ${String(page)}`], total: 60 });

@Component({
  imports: [PagedList],
  template: `
    @if (result(); as result) {
      <app-paged-list [total]="result.total" [loading]="loading()" [(page)]="page" [(pageSize)]="pageSize">
        <ul aria-label="Řádky">
          @for (item of result.items; track item) {
            <li>{{ item }}</li>
          }
        </ul>
      </app-paged-list>
    }
  `,
})
class Host {
  readonly page = signal(1);
  readonly pageSize = signal(20);
  /** The page the server answered last. */
  readonly answered = signal(1);
  readonly loading = (): boolean => this.answered() !== this.page();
  protected readonly result = keptPage({
    hasValue: () => !this.loading(),
    value: () => (this.loading() ? undefined : pageOf(this.page())),
    isLoading: this.loading,
  });
}

describe('PagedList', () => {
  it('keeps the shown rows under a status until the page asked for last arrives', async () => {
    const { fixture } = await render(Host);
    const next = screen.getByRole('button', { name: 'Další stránka' });

    await userEvent.click(next);
    expect(screen.getByText('Řádek 1')).toBeTruthy();
    expect(screen.getByRole('status').textContent).toContain('Načítám stránku…');

    await userEvent.click(next);
    fixture.componentInstance.answered.set(3);
    fixture.detectChanges();

    expect(await screen.findByText('Řádek 3')).toBeTruthy();
    expect(screen.queryByText('Řádek 1')).toBeNull();
    expect(screen.queryByText('Načítám stránku…')).toBeNull();
  });
});
