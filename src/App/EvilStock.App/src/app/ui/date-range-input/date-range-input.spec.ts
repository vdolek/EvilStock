import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { DateRangeInput } from './date-range-input';

async function setup() {
  const changed = vi.fn<(range: { from: string; to: string }) => void>();
  await render(DateRangeInput, {
    inputs: { label: 'Vlastní období', from: '2026-11-03', to: '2026-12-09', max: '2026-12-15' },
    on: { rangeChange: changed },
  });
  return changed;
}

describe('DateRangeInput', () => {
  it('emits a typed day with the other end, and an empty day for text that is not one', async () => {
    const changed = await setup();
    const user = userEvent.setup();
    const from = screen.getByRole('textbox', { name: 'Od' });

    await user.clear(from);
    await user.type(from, '1. 10. 2026');
    await user.tab();
    expect(changed).toHaveBeenLastCalledWith({ from: '2026-10-01', to: '2026-12-09' });

    const to = screen.getByRole('textbox', { name: 'Do' });
    await user.clear(to);
    await user.type(to, '31. 2. 2026');
    await user.tab();
    expect(changed).toHaveBeenLastCalledWith({ from: '2026-11-03', to: '' });
  });

  it('applies the range of a second click in the calendar and closes it on a desktop', async () => {
    const changed = await setup();
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'Vybrat období v kalendáři' }));
    const month = await waitFor(() => {
      const root = [...document.querySelectorAll('calendar-month')].at(1)?.shadowRoot;
      if (!root?.querySelector('button')) throw new Error('The month is not drawn yet.');
      return within(root as unknown as HTMLElement);
    });
    await user.click(month.getByRole('button', { name: '1. prosince' }));
    expect(changed).not.toHaveBeenCalled();
    await user.click(month.getByRole('button', { name: '4. prosince' }));

    expect(changed).toHaveBeenCalledExactlyOnceWith({ from: '2026-12-01', to: '2026-12-04' });
    expect(screen.queryByRole('dialog')).toBeNull();
  });
});
