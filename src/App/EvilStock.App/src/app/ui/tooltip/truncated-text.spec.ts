import { Component, signal } from '@angular/core';
import { render, screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { TruncatedText } from './truncated-text';

@Component({
  hostDirectives: [TruncatedText],
  template: `
    @if (shown()) {
      <span class="cut">
        <a href="#cut">Vanguard FTSE All-World UCITS ETF</a>
        · <span class="private-value">12 ks</span>
      </span>
    }
    <span class="cut">Krátký</span>
  `,
  styles: '.cut { display: block; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }',
})
class Host {
  readonly shown = signal(true);
}

/** jsdom lays nothing out: the first text is made wider than its box. */
async function setup() {
  const { fixture } = await render(Host);
  const cut = screen.getByRole('link').parentElement;
  if (!cut) throw new Error('The link lies in the cut box.');
  Object.defineProperty(cut, 'scrollWidth', { value: 240 });
  Object.defineProperty(cut, 'clientWidth', { value: 120 });
  return { user: userEvent.setup(), host: fixture.componentInstance };
}

const tooltip = () => document.querySelector<HTMLElement>('.tooltip');

describe('TruncatedText', () => {
  it('shows the whole text of an element cut off with an ellipsis on hover and closes on leaving', async () => {
    const { user } = await setup();

    await user.hover(screen.getByRole('link'));
    expect(tooltip()?.hidden).toBe(false);
    expect(tooltip()?.textContent).toBe('Vanguard FTSE All-World UCITS ETF · 12 ks');

    await user.unhover(screen.getByRole('link'));
    expect(tooltip()?.hidden).toBe(true);
  });

  it('shows it on focus and closes on Esc', async () => {
    const { user } = await setup();

    await user.tab();
    expect(tooltip()?.hidden).toBe(false);

    await user.keyboard('{Escape}');
    expect(tooltip()?.hidden).toBe(true);
  });

  it('shows nothing for a text that fits', async () => {
    const { user } = await setup();

    await user.hover(screen.getByText('Krátký'));

    expect(tooltip()?.hidden).toBe(true);
  });

  it('keeps a private value blurrable in the tooltip', async () => {
    const { user } = await setup();

    await user.hover(screen.getByRole('link'));

    expect(tooltip()?.querySelector('.private-value')?.textContent).toBe('12 ks');
  });

  it('closes when its text leaves the page under a still pointer', async () => {
    const { user, host } = await setup();
    await user.hover(screen.getByRole('link'));

    host.shown.set(false);

    await waitFor(() => {
      expect(tooltip()?.hidden).toBe(true);
    });
  });
});
