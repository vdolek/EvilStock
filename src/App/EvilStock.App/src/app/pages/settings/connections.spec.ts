import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { render, screen, waitFor, within } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { KeySource, type SourceKeyListItem } from '../../api/generated/model';
import { respond } from '../import/fixtures';
import { Connections } from './connections';

const url = '/api/source-keys';

const none: SourceKeyListItem = {
  encryptionConfigured: true,
  items: [
    { source: KeySource.Trading212, unreadable: false },
    { source: KeySource.NodeReal, unreadable: false },
  ],
};

const saved: SourceKeyListItem = {
  encryptionConfigured: true,
  items: [
    { source: KeySource.Trading212, saved: '2026-12-09T10:00:00Z', hint: 'xyz', unreadable: false },
    { source: KeySource.NodeReal, unreadable: false },
  ],
};

async function setup(keys: SourceKeyListItem) {
  await render(Connections, { providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  await respond('GET', url, keys);
  return screen.findByRole('region', { name: 'Trading 212' });
}

describe('Connections', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
  });

  it('renders the state of each key without the key', async () => {
    const card = await setup(saved);

    expect(within(card).getByText('Připojeno')).toBeTruthy();
    expect(within(card).getByText('•••• •••• xyz')).toBeTruthy();
    const node = screen.getByRole('region', { name: 'NodeReal' });
    expect(within(node).getByText('Nenastaveno')).toBeTruthy();
  });

  it('saves a key the source accepted and keeps the dialog open for one it refused', async () => {
    const card = await setup(none);
    const user = userEvent.setup();
    await user.click(within(card).getByRole('button', { name: 'Nastavit klíč' }));
    const dialog = screen.getByRole('dialog', { name: 'Nastavit klíč Trading 212' });
    await user.type(within(dialog).getByLabelText(/^Klíč API/), ' key-1 ');
    await user.type(within(dialog).getByLabelText(/^Tajný klíč/), 'secret');
    await user.click(within(dialog).getByRole('button', { name: 'Ověřit a uložit' }));

    const refused = await respond('PUT', `${url}/trading212`, null, 422);
    expect(refused.request.body).toEqual({ apiKey: 'key-1', apiSecret: 'secret' });
    expect(await within(dialog).findByText(/Trading 212 klíč odmítl/)).toBeTruthy();

    await user.click(within(dialog).getByRole('button', { name: 'Ověřit a uložit' }));
    await respond('PUT', `${url}/trading212`, null, 204);
    await respond('GET', url, saved);

    expect(await screen.findByText(/Klíč Trading 212 je ověřený a uložený/)).toBeTruthy();
    expect(screen.queryByRole('dialog')).toBeNull();
  });

  it('asks for a key in its format before sending it', async () => {
    await setup(none);
    const user = userEvent.setup();
    await user.click(
      within(screen.getByRole('region', { name: 'NodeReal' })).getByRole('button', { name: 'Nastavit klíč' }),
    );
    const dialog = screen.getByRole('dialog', { name: 'Nastavit klíč NodeReal' });
    expect(within(dialog).queryByLabelText(/^Tajný klíč/)).toBeNull();
    await user.type(within(dialog).getByLabelText(/^Klíč API/), 'key-1');
    await user.click(within(dialog).getByRole('button', { name: 'Ověřit a uložit' }));

    expect(await within(dialog).findByText('Klíč smí obsahovat jen písmena a číslice.')).toBeTruthy();
  });

  it('deletes a key once confirmed', async () => {
    const card = await setup(saved);
    const user = userEvent.setup();
    await user.click(within(card).getByRole('button', { name: 'Smazat klíč' }));
    const dialog = screen.getByRole('dialog', { name: 'Smazat klíč Trading 212?' });
    await user.click(within(dialog).getByRole('button', { name: 'Smazat klíč' }));

    await respond('DELETE', `${url}/Trading212`, null, 204);
    await respond('GET', url, none);
    expect(await screen.findByText(/Klíč Trading 212 je smazaný/)).toBeTruthy();
  });

  it('tells the result of a check', async () => {
    const card = await setup(saved);
    await userEvent.setup().click(within(card).getByRole('button', { name: 'Ověřit spojení' }));

    await respond('POST', `${url}/Trading212/check`, null, 502);
    expect(await within(card).findByText(/Trading 212 neodpověděl/)).toBeTruthy();
  });

  it('allows no key without the encryption key of the deployment', async () => {
    const card = await setup({ ...none, encryptionConfigured: false });

    expect(screen.getByText(/Nasazení nemá šifrovací klíč/)).toBeTruthy();
    await waitFor(() => {
      expect(within(card).getByRole('button', { name: 'Nastavit klíč' }).hasAttribute('disabled')).toBe(true);
    });
  });
});
