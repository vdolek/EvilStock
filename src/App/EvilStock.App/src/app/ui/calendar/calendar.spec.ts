import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { Calendar } from './calendar';
import { pragueDay } from './day';

/** The days lie in the shadow root of cally's month; the range mode has two. */
async function days(index = 0) {
  const month = await waitFor(() => {
    const root = [...document.querySelectorAll('calendar-month')].at(index)?.shadowRoot;
    if (!root?.querySelector('button')) throw new Error('The month is not drawn yet.');
    return root;
  });
  // Testing Library types its container as an element; a shadow root answers the same queries.
  return within(month as unknown as HTMLElement);
}

async function setup(inputs: { value?: string; min?: string; max?: string }) {
  const chosen = vi.fn<(day: string) => void>();
  await render(Calendar, { inputs, on: { valueChange: chosen } });
  return chosen;
}

describe('Calendar', () => {
  it('emits a clicked day in the API form', async () => {
    const chosen = await setup({ value: '2026-12-09', min: '2026-01-01', max: '2026-12-15' });

    await userEvent.setup().click((await days()).getByRole('button', { name: '10. prosince' }));

    expect(chosen).toHaveBeenCalledWith('2026-12-10');
  });

  it('offers no day outside min and max', async () => {
    const chosen = await setup({ value: '2026-12-09', min: '2026-12-03', max: '2026-12-15' });
    const month = await days();

    expect(month.getByRole('button', { name: '16. prosince' })).toHaveProperty('disabled', true);
    expect(month.getByRole('button', { name: '2. prosince' })).toHaveProperty('disabled', true);
    await userEvent.setup().click(month.getByRole('button', { name: '16. prosince' }));
    expect(chosen).not.toHaveBeenCalled();
  });

  it('moves by a year and a month within the limits', async () => {
    await setup({ value: '2026-12-09', min: '2025-11-20', max: '2026-12-15' });
    const user = userEvent.setup();
    expect(screen.getByRole('button', { name: 'O rok dál' })).toHaveProperty('disabled', true);

    await user.click(screen.getByRole('button', { name: 'O rok zpět' }));
    expect(screen.getByText('prosinec')).toBeTruthy();
    expect(screen.getByText('2025')).toBeTruthy();

    await user.click(screen.getByRole('button', { name: 'Předchozí měsíc' }));
    expect(screen.getByText('listopad')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Předchozí měsíc' })).toHaveProperty('disabled', true);
    expect((await days()).getByRole('button', { name: '19. listopadu' })).toHaveProperty('disabled', true);
  });

  it('chooses today with Dnes', async () => {
    const chosen = await setup({ value: '2026-01-09' });

    await userEvent.setup().click(screen.getByRole('button', { name: 'Dnes' }));

    expect(chosen).toHaveBeenCalledWith(pragueDay(new Date()));
  });

  it('disables Dnes when today is outside the limits', async () => {
    await setup({ value: '2001-01-09', min: '2000-01-01', max: '2001-12-31' });

    expect(screen.getByRole('button', { name: 'Dnes' })).toHaveProperty('disabled', true);
  });

  it('opens on today when the value and a limit are no real days', async () => {
    const chosen = await setup({ value: '2020-13-45', max: '2020-13-45' });
    const today = pragueDay(new Date());

    expect(screen.getByText(today.slice(0, 4))).toBeTruthy();
    await userEvent.setup().click(screen.getByRole('button', { name: 'Dnes' }));
    expect(chosen).toHaveBeenCalledWith(today);
  });
});

describe('Calendar in the range mode', () => {
  async function setupRange(inputs: { from: string; to: string; min?: string; max?: string }) {
    const chosen = vi.fn<(range: { from: string; to: string }) => void>();
    await render(Calendar, { inputs: { mode: 'range', ...inputs }, on: { rangeChange: chosen } });
    return chosen;
  }

  it('chooses a range by two clicks in either order and counts its days', async () => {
    const chosen = await setupRange({ from: '2026-11-03', to: '2026-12-09', max: '2026-12-15' });
    const user = userEvent.setup();

    await user.click((await days(1)).getByRole('button', { name: '10. prosince' }));
    expect(screen.getByText(/^Začátek/)).toBeTruthy();
    await user.click((await days(1)).getByRole('button', { name: '3. prosince' }));

    expect(chosen).toHaveBeenCalledExactlyOnceWith({ from: '2026-12-03', to: '2026-12-10' });
    expect(screen.getByText(/· 8 dní$/)).toBeTruthy();
  });

  it('chooses a whole month by its heading, inside the limits, in place of a started range', async () => {
    const chosen = await setupRange({ from: '2026-11-03', to: '2026-12-09', min: '2026-11-02', max: '2026-12-15' });
    const user = userEvent.setup();

    await user.click((await days(1)).getByRole('button', { name: '10. prosince' }));
    await user.click(screen.getByRole('button', { name: 'Vybrat celý měsíc prosinec 2026' }));
    expect(chosen).toHaveBeenLastCalledWith({ from: '2026-12-01', to: '2026-12-15' });
    expect(screen.queryByText(/^Začátek/), 'the started range is dropped').toBeNull();

    await user.click(screen.getByRole('button', { name: 'Vybrat celý měsíc listopad 2026' }));
    expect(chosen).toHaveBeenLastCalledWith({ from: '2026-11-02', to: '2026-11-30' });
    expect(chosen).toHaveBeenCalledTimes(2);
  });

  it('shows the month of the end and the one before it, offering no day after max', async () => {
    await setupRange({ from: '2026-11-03', to: '2026-12-09', max: '2026-12-15' });

    expect(screen.getByText('listopad')).toBeTruthy();
    expect(screen.getByText('prosinec')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Další měsíc' })).toHaveProperty('disabled', true);
    expect((await days(1)).getByRole('button', { name: '16. prosince' })).toHaveProperty('disabled', true);
  });

  it('keeps the first click while the arrows page back', async () => {
    const chosen = await setupRange({ from: '2026-11-03', to: '2026-12-09', max: '2026-12-15' });
    const user = userEvent.setup();

    await user.click((await days(0)).getByRole('button', { name: '5. listopadu' }));
    await user.click(screen.getByRole('button', { name: 'Předchozí měsíc' }));
    expect(screen.getByText('říjen')).toBeTruthy();
    await user.click((await days(0)).getByRole('button', { name: '20. října' }));

    expect(chosen).toHaveBeenCalledExactlyOnceWith({ from: '2026-10-20', to: '2026-11-05' });
  });

  it('pages back from the months the keyboard moved to', async () => {
    await setupRange({ from: '2026-10-03', to: '2026-11-20' });
    const user = userEvent.setup();

    (await days(0)).getByRole('button', { name: '3. října' }).focus();
    await user.keyboard('{ArrowDown>9/}');
    expect(screen.getByText('prosinec')).toBeTruthy();
    await user.click(screen.getByRole('button', { name: 'Předchozí měsíc' }));

    expect(screen.getByText('říjen')).toBeTruthy();
    expect((await days(0)).getByRole('button', { name: '1. října' })).toBeTruthy();
  });
});
