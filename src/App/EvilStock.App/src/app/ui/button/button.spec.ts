import { ApplicationRef, Component, EnvironmentInjector, createComponent, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { render, screen } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { Tooltip } from '../tooltip/tooltip';
import { Button } from './button';

@Component({
  imports: [Button, Tooltip],
  template: `
    <form (submit)="$event.preventDefault(); submits.set(submits() + 1)">
      <button appButton type="submit" icon="device-floppy" [busy]="saving()">Uložit</button>
      <button appButton type="button" icon="x" [waiting]="saving()" (click)="cancels.set(cancels() + 1)">Zrušit</button>
    </form>
    <button
      appButton
      type="button"
      icon="refresh"
      aria-label="Stáhnout ceny"
      appTooltip="Stáhnout ceny"
      [busy]="downloading()"
      (click)="downloads.set(downloads() + 1)"
    ></button>
  `,
})
class Host {
  readonly saving = signal(false);
  readonly submits = signal(0);
  readonly cancels = signal(0);
  readonly downloading = signal(false);
  readonly downloads = signal(0);
}

async function setup() {
  const { fixture } = await render(Host);
  return { user: userEvent.setup(), host: fixture.componentInstance, fixture };
}

const busyText = 'Akce ještě probíhá, počkejte na její dokončení.';
const waitingText = 'Probíhá jiná akce, počkejte na její dokončení.';
const shownTooltips = () =>
  [...document.querySelectorAll<HTMLElement>('.tooltip')].filter((tip) => !tip.hidden).map((tip) => tip.textContent);

describe('Button', () => {
  it('ignores a press while busy, stays focusable and says why', async () => {
    const { user, host, fixture } = await setup();
    const save = screen.getByRole<HTMLButtonElement>('button', { name: 'Uložit' });

    await user.click(save);
    expect(host.submits()).toBe(1);
    host.saving.set(true);
    await fixture.whenStable();
    expect(shownTooltips()).toEqual([]);

    await user.click(save);
    expect(host.submits()).toBe(1);
    expect(save.disabled).toBe(false);
    expect(save.getAttribute('aria-disabled')).toBe('true');
    expect(shownTooltips()).toEqual([busyText]);
    expect(document.getElementById(save.getAttribute('aria-describedby') ?? '')?.textContent).toBe(busyText);

    host.saving.set(false);
    await fixture.whenStable();
    expect(save.hasAttribute('aria-disabled')).toBe(false);
    expect(save.hasAttribute('aria-describedby')).toBe(false);
  });

  it('ignores a press while another action runs and says why', async () => {
    const { user, host, fixture } = await setup();
    const cancel = screen.getByRole('button', { name: 'Zrušit' });

    host.saving.set(true);
    await fixture.whenStable();
    await user.click(cancel);
    expect(host.cancels()).toBe(0);
    expect(shownTooltips()).toEqual([waitingText]);

    host.saving.set(false);
    await fixture.whenStable();
    await user.click(cancel);
    expect(host.cancels()).toBe(1);
    expect(shownTooltips()).toEqual([]);
  });

  it('shows the busy reason in place of its own tooltip', async () => {
    const { user, host, fixture } = await setup();
    const download = screen.getByRole('button', { name: 'Stáhnout ceny' });

    host.downloading.set(true);
    await fixture.whenStable();
    await user.click(download);
    expect(host.downloads()).toBe(0);
    expect(shownTooltips()).toEqual([busyText]);

    host.downloading.set(false);
    await fixture.whenStable();
    await user.hover(download);
    expect(shownTooltips()).toEqual(['Stáhnout ceny']);
  });

  it('is checked at the bootstrap, where its icon comes before the view around it', () => {
    const applicationRef = TestBed.inject(ApplicationRef);
    // The order of a bootstrap: created first, attached after.
    const view = createComponent(Host, { environmentInjector: TestBed.inject(EnvironmentInjector) });
    applicationRef.attachView(view.hostView);

    expect(() => {
      applicationRef.tick();
    }).not.toThrow();
    view.destroy();
  });
});
