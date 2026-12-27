import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { ErrorDialog } from './error-dialog';
import { UnexpectedErrors } from './unexpected-errors';

async function setup() {
  const view = await render(ErrorDialog, { providers: [provideHttpClient(), provideHttpClientTesting()] });
  TestBed.inject(HttpTestingController).expectOne('/version').flush({ version: '1.2.3' });
  // The report is set after the running task.
  const shown = async () => {
    await Promise.resolve();
    await view.fixture.whenStable();
  };
  return { shown, errors: TestBed.inject(UnexpectedErrors), user: userEvent.setup() };
}

describe('ErrorDialog', () => {
  it('copies the details of a server error while they are folded', async () => {
    const { shown, errors, user } = await setup();
    const written = vi.spyOn(navigator.clipboard, 'writeText');

    errors.serverFailed('GET', '/api/assets?q=1', new HttpErrorResponse({ status: 502 }));
    await shown();
    await user.click(screen.getByRole('button', { name: 'Kopírovat' }));

    expect(screen.getByRole('button', { name: 'Podrobnosti' }).getAttribute('aria-expanded')).toBe('false');
    const text = written.mock.lastCall?.[0] ?? '';
    expect(text).toContain('Chyba: 502 Bad Gateway\nPožadavek: GET /api/assets\n');
    expect(text).toContain('Verze: 1.2.3\n');
    expect(text, 'an unknown row is left out').not.toContain('ID trasy');
    expect(await screen.findByRole('button', { name: 'Zkopírováno' })).toBeTruthy();
  });

  it('unfolds the details of a browser error with its stack, folded again for the next one', async () => {
    const { shown, errors, user } = await setup();

    errors.thrown(new TypeError('x is not a function'));
    await shown();
    await user.click(screen.getByRole('button', { name: 'Podrobnosti' }));

    expect(screen.getByText('TypeError: x is not a function')).toBeTruthy();
    expect(screen.getByLabelText('Zásobník volání').textContent).toContain('x is not a function');

    // The dialog's cross.
    const [close] = screen.getAllByRole('button', { name: 'Zavřít' }) as [HTMLElement];
    await user.click(close);
    errors.thrown(new Error('next'));
    await shown();

    expect(screen.getByRole('button', { name: 'Podrobnosti' }).getAttribute('aria-expanded')).toBe('false');
  });

  it('opens for an error that arrives right as the user closes it', async () => {
    const { shown, errors } = await setup();
    errors.thrown(new Error('first'));
    await shown();

    const [close] = screen.getAllByRole('button', { name: 'Zavřít' }) as [HTMLElement];
    close.click();
    errors.thrown(new Error('next'));
    await shown();

    expect(screen.getByRole<HTMLDialogElement>('dialog').open).toBe(true);
  });
});
