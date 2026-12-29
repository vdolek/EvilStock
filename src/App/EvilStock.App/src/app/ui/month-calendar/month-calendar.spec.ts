import { render, screen } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { MonthCalendar } from './month-calendar';

async function setup(inputs: { from?: string; to?: string; min?: string; max?: string }) {
  const changed = vi.fn<(range: { from: string; to: string }) => void>();
  await render(MonthCalendar, { inputs, on: { rangeChange: changed } });
  return changed;
}

describe('MonthCalendar', () => {
  it('emits the days of the months between two clicks, inside the limits', async () => {
    const changed = await setup({ from: '2026-01-01', to: '2026-12-15', min: '2021-01-04', max: '2026-12-15' });
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'prosinec 2026' }));
    expect(changed).not.toHaveBeenCalled();
    await user.click(screen.getByRole('button', { name: 'říjen 2025' }));
    expect(changed).toHaveBeenLastCalledWith({ from: '2025-10-01', to: '2026-12-15' });

    await user.click(screen.getByRole('button', { name: 'únor 2026' }));
    await user.click(screen.getByRole('button', { name: 'únor 2026' }));
    expect(changed).toHaveBeenLastCalledWith({ from: '2026-02-01', to: '2026-02-28' });
  });

  it('chooses a whole year by its heading, inside the limits, in place of a started range', async () => {
    const changed = await setup({ from: '2026-03-01', to: '2026-10-31', min: '2025-05-20', max: '2026-12-15' });
    const user = userEvent.setup();

    await user.click(screen.getByRole('button', { name: 'únor 2026' }));
    await user.click(screen.getByRole('button', { name: 'Vybrat celý rok 2026' }));
    expect(changed).toHaveBeenLastCalledWith({ from: '2026-01-01', to: '2026-12-15' });
    expect(screen.getByText(/· 12 měsíců$/), 'the started range is dropped').toBeTruthy();

    await user.click(screen.getByRole('button', { name: 'Vybrat celý rok 2025' }));
    expect(changed).toHaveBeenLastCalledWith({ from: '2025-05-20', to: '2025-12-31' });
    expect(changed).toHaveBeenCalledTimes(2);
  });

  it('offers no year outside the limits', async () => {
    await setup({ from: '2026-03-01', to: '2026-12-15', min: '2026-03-01', max: '2026-12-15' });

    expect(screen.getByRole('button', { name: 'Vybrat celý rok 2025' })).toHaveProperty('disabled', true);
    expect(screen.getByRole('button', { name: 'Vybrat celý rok 2026' })).toHaveProperty('disabled', false);
  });

  it('offers no month outside the limits and moves by a year within them', async () => {
    await setup({ from: '2026-01-01', to: '2026-03-31', min: '2024-05-20', max: '2026-12-15' });
    const user = userEvent.setup();
    expect(screen.getByRole('button', { name: 'O rok dál' })).toHaveProperty('disabled', true);

    await user.click(screen.getByRole('button', { name: 'O rok zpět' }));

    expect(screen.getByRole('button', { name: 'O rok zpět' })).toHaveProperty('disabled', true);
    expect(screen.getByRole('button', { name: 'duben 2024' })).toHaveProperty('disabled', true);
    expect(screen.getByRole('button', { name: 'květen 2024' })).toHaveProperty('disabled', false);
  });

  it('ends with the year of max when the data starts in that year', async () => {
    await setup({ from: '2026-03-01', to: '2026-12-15', min: '2026-03-01', max: '2026-12-15' });

    expect(screen.getByRole('button', { name: 'prosinec 2026' })).toHaveProperty('disabled', false);
    expect(screen.queryByRole('button', { name: 'leden 2027' })).toBeNull();
  });
});
