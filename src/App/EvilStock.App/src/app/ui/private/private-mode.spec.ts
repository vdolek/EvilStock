import { TestBed } from '@angular/core/testing';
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

  it('reads the former private mode as the blur', () => {
    localStorage.setItem('evilstock.private-mode', 'on');

    expect(privateMode().mode()).toBe('blur');
    expect(document.documentElement.classList.contains('private-mode')).toBe(true);
  });

  it('shows amounts and quantities times one factor, keeps unit prices and keeps the factor for the next visit', () => {
    vi.spyOn(Math, 'random').mockReturnValue(0);
    privateMode().choose('sample');
    TestBed.tick();

    expect(formatMoney(10000)).toBe('3\u00a0000\u00a0Kč');
    expect(formatQuantity(10)).toBe('3');
    expect(formatExactQuantity(0.00258111)).toBe('0,0007743');
    expect(formatUnitPrice(1451)).toBe('1\u00a0451\u00a0Kč');
    expect(document.documentElement.classList.contains('private-mode')).toBe(false);

    amountScale.set(1);
    expect(revisit().mode()).toBe('sample');
    expect(formatMoney(10000)).toBe('3\u00a0000\u00a0Kč');
  });

  it('draws a new factor each time the sample amounts are switched on and shows real amounts when off', () => {
    vi.spyOn(Math, 'random').mockReturnValueOnce(0).mockReturnValueOnce(0.999999);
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
