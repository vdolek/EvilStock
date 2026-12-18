import { render, screen } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { Quantity } from './quantity';

const tooltip = () => document.querySelector<HTMLElement>('.tooltip');

describe('Quantity', () => {
  it('shows the exact quantity in a blurrable tooltip where it was rounded', async () => {
    await render(Quantity, { inputs: { value: 0.34461317, prefix: '+' } });

    await userEvent.setup().hover(screen.getByText('+0,3446'));
    expect(tooltip()?.hidden).toBe(false);
    expect(tooltip()?.querySelector('.private-value')?.textContent).toBe('+0,34461317');
  });

  it('has no tooltip for a quantity shown whole', async () => {
    await render(Quantity, { inputs: { value: 0.0804 } });

    expect(screen.getByText('0,0804').getAttribute('aria-describedby')).toBeNull();
  });
});
