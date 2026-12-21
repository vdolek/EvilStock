import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Session } from '../../auth/session';
import { formatExactQuantity, formatMoney, formatQuantity, formatUnitPrice } from '../format';
import { amountScale } from './amount-scale';
import { PrivateMode, drawScale } from './private-mode';

function privateMode(): PrivateMode {
  const mode = TestBed.inject(PrivateMode);
  TestBed.tick();
  return mode;
}

/** The same device on its next visit. */
function revisit(): PrivateMode {
  TestBed.resetTestingModule();
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  return privateMode();
}

describe('drawScale', () => {
  it('draws from 0.3 to 3 and never close to 1', () => {
    expect(drawScale(() => 0)).toBeCloseTo(0.3);
    expect(drawScale(() => 0.999999)).toBeCloseTo(3, 4);
    for (let step = 0; step < 1000; step++) {
      const scale = drawScale(() => step / 1000);
      expect(scale <= 0.75 || scale >= 1.33).toBe(true);
    }
  });
});

describe('PrivateMode', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
    TestBed.resetTestingModule();
    amountScale.set(1);
  });

  function configure() {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  }

  async function signIn(): Promise<HttpTestingController> {
    const controller = TestBed.inject(HttpTestingController);
    const checked = TestBed.inject(Session).check();
    controller
      .expectOne('/api/auth/me')
      .flush({ email: 'jmeno@example.com', accessTokenExpires: '2026-12-08T10:15:00Z' });
    await checked;
    TestBed.tick();
    return controller;
  }

  it('reads the former private mode as the blur', () => {
    configure();
    localStorage.setItem('evilstock.private-mode', 'on');

    expect(privateMode().mode()).toBe('blur');
    expect(document.documentElement.classList.contains('private-mode')).toBe(true);
  });

  it('starts with the device copy, then takes the users mode with a new factor on every load', async () => {
    vi.spyOn(Math, 'random').mockReturnValueOnce(0).mockReturnValueOnce(0.999999);
    configure();
    localStorage.setItem('evilstock.private-mode', 'blur');
    const mode = privateMode();
    expect(mode.mode()).toBe('blur');

    const controller = await signIn();
    controller.expectOne('/api/settings').flush({ privacy: 'Sample' });
    TestBed.tick();

    expect(mode.mode()).toBe('sample');
    expect(formatMoney(10000)).toBe('3\u00a0000\u00a0Kč');
    expect(document.documentElement.classList.contains('private-mode')).toBe(false);
    expect(localStorage.getItem('evilstock.private-mode')).toBe('sample');

    amountScale.set(1);
    expect(revisit().mode()).toBe('sample');
    expect(formatMoney(10000)).toBe('30\u00a0000\u00a0Kč');
  });

  it('saves a choice as the users mode and keeps it over a load that answers later', async () => {
    configure();
    const mode = privateMode();
    const controller = await signIn();
    const load = controller.expectOne('/api/settings');

    mode.choose('blur');
    const save = controller.expectOne({ method: 'PUT', url: '/api/settings/privacy' });
    load.flush({ privacy: 'Off' });
    TestBed.tick();

    expect(save.request.body).toEqual({ mode: 'Blur' });
    expect(mode.mode()).toBe('blur');
  });

  it('keeps the device copy of a user who never saved a mode and saves it as theirs', async () => {
    configure();
    localStorage.setItem('evilstock.private-mode', 'blur');
    const mode = privateMode();
    const controller = await signIn();

    controller.expectOne('/api/settings').flush({ privacy: null });
    TestBed.tick();

    expect(mode.mode()).toBe('blur');
    expect(controller.expectOne({ method: 'PUT', url: '/api/settings/privacy' }).request.body).toEqual({
      mode: 'Blur',
    });
  });

  it('saves quick choices one after another, so the last one stays', async () => {
    configure();
    const mode = privateMode();
    const controller = await signIn();
    controller.expectOne('/api/settings').flush({ privacy: 'Off' });

    mode.choose('blur');
    mode.choose('sample');
    const first = controller.expectOne({ method: 'PUT', url: '/api/settings/privacy' });
    expect(first.request.body).toEqual({ mode: 'Blur' });
    first.flush(null);

    expect(controller.expectOne({ method: 'PUT', url: '/api/settings/privacy' }).request.body).toEqual({
      mode: 'Sample',
    });
  });

  it('shows amounts and quantities times one factor and keeps unit prices', () => {
    vi.spyOn(Math, 'random').mockReturnValue(0);
    configure();
    privateMode().choose('sample');
    TestBed.tick();

    expect(formatMoney(10000)).toBe('3\u00a0000\u00a0Kč');
    expect(formatQuantity(10)).toBe('3');
    expect(formatExactQuantity(0.00258111)).toBe('0,0007743');
    expect(formatUnitPrice(1451)).toBe('1\u00a0451\u00a0Kč');
  });

  it('draws a new factor each time the sample amounts are switched on and shows real amounts when off', () => {
    vi.spyOn(Math, 'random').mockReturnValueOnce(0).mockReturnValueOnce(0.999999);
    configure();
    const mode = privateMode();

    mode.choose('sample');
    TestBed.tick();
    expect(formatMoney(10000)).toBe('3\u00a0000\u00a0Kč');

    mode.choose('off');
    TestBed.tick();
    expect(formatMoney(10000)).toBe('10\u00a0000\u00a0Kč');

    mode.choose('sample');
    TestBed.tick();
    expect(formatMoney(10000)).toBe('30\u00a0000\u00a0Kč');
  });
});
