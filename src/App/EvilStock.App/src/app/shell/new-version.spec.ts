import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen, waitFor } from '@testing-library/angular';
import { userEvent } from '@testing-library/user-event';
import { PageLoad } from '../errors/page-load';
import { NewVersion } from './new-version';

const build = { version: '1.2.3', commit: 'a', committedAt: null, builtAt: '2026-12-08T10:20:00Z' };
const offer = 'Je tu nová verze';

async function setup() {
  const pageLoad = { reload: vi.fn() };
  await render(NewVersion, {
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: PageLoad, useValue: pageLoad }],
  });
  const controller = TestBed.inject(HttpTestingController);
  const answer = async (body: object) => {
    const request = await waitFor(() => controller.expectOne('/version'));
    request.flush(body);
  };
  const comeBack = async (body: object) => {
    document.dispatchEvent(new Event('visibilitychange'));
    TestBed.tick();
    await answer(body);
  };
  await answer(build);
  return { pageLoad, comeBack };
}

describe('NewVersion', () => {
  it('offers the build deployed since the application was opened and loads it', async () => {
    const { pageLoad, comeBack } = await setup();
    await comeBack(build);
    expect(screen.queryByText(offer), 'the same build is no news').toBeNull();

    await comeBack({ ...build, commit: 'b' });
    await userEvent.setup().click(await screen.findByRole('button', { name: 'Načíst' }));

    expect(pageLoad.reload).toHaveBeenCalledOnce();
  });

  it('stays hidden after the cross', async () => {
    const { comeBack } = await setup();
    await comeBack({ ...build, commit: 'b' });
    await userEvent.setup().click(await screen.findByRole('button', { name: 'Skrýt nabídku nové verze' }));

    await comeBack({ ...build, commit: 'c' });

    expect(screen.queryByText(offer), 'hidden until the next opening').toBeNull();
  });
});
