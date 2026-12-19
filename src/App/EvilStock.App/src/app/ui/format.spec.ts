import {
  formatAnnualPercent,
  formatCurrency,
  formatCurrencyUnitPrice,
  formatMoney,
  formatPercent,
  formatPoints,
  formatQuantity,
  formatShare,
  formatSignedMoney,
  formatUnitPrice,
} from './format';

describe('formatQuantity', () => {
  it('keeps four decimals and four significant digits below one, without trailing zeros', () => {
    expect(formatQuantity(0.34461317)).toBe('0,3446');
    expect(formatQuantity(12.123456)).toBe('12,1235');
    expect(formatQuantity(0.00258111)).toBe('0,002581');
    expect(formatQuantity(0.0804)).toBe('0,0804');
    expect(formatQuantity(10)).toBe('10');
  });
});

describe('formatUnitPrice', () => {
  it('keeps whole crowns and four significant digits below that', () => {
    expect(formatUnitPrice(1451.23)).toBe('1\u00a0451\u00a0Kč');
    expect(formatUnitPrice(84.374)).toBe('84,37\u00a0Kč');
    expect(formatUnitPrice(0.40123)).toBe('0,4012\u00a0Kč');
  });
});

describe('formatCurrencyUnitPrice', () => {
  it('keeps two decimals and four significant digits below that', () => {
    expect(formatCurrencyUnitPrice(3, 'EUR')).toBe('3,00\u00a0EUR');
    expect(formatCurrencyUnitPrice(60.8213, 'EUR')).toBe('60,82\u00a0EUR');
    expect(formatCurrencyUnitPrice(8.1712, 'USD')).toBe('8,17\u00a0USD');
    expect(formatCurrencyUnitPrice(0.40123, 'USD')).toBe('0,4012\u00a0USD');
  });
});

describe('formatMoney', () => {
  it('keeps crowns from 100 Kč, hellers below where there are any and never shows a nonzero amount as zero', () => {
    expect(formatMoney(1476.28)).toBe('1\u00a0476\u00a0Kč');
    expect(formatMoney(49)).toBe('49\u00a0Kč');
    expect(formatMoney(0.4)).toBe('0,40\u00a0Kč');
    expect(formatMoney(0.0012)).toBe('0,0012\u00a0Kč');
    expect(formatMoney(1e-12)).toBe('0\u00a0Kč');
    expect(formatSignedMoney(1.23)).toBe('+1,23\u00a0Kč');
    expect(formatSignedMoney(-2100)).toBe('-2\u00a0100\u00a0Kč');
  });
});

describe('formatCurrency', () => {
  it('keeps two decimals and two significant digits below a cent', () => {
    expect(formatCurrency(60.8213, 'EUR')).toBe('60,82\u00a0EUR');
    expect(formatCurrency(0.0012, 'USD')).toBe('0,0012\u00a0USD');
  });
});

describe('formatPercent', () => {
  it('keeps one decimal and two significant digits below 1 %', () => {
    expect(formatPercent(0.112)).toBe('+11,2\u00a0%');
    expect(formatPercent(0.00042)).toBe('+0,042\u00a0%');
    expect(formatShare(0.00042)).toBe('0,042\u00a0%');
    expect(formatAnnualPercent(0.000004)).toBe('+0,0004\u00a0% ročně');
  });
});

describe('formatPoints', () => {
  it('shows a difference of returns in percentage points with a sign and one decimal', () => {
    expect(formatPoints(0.033)).toBe('+3,3\u00a0p.\u00a0b.');
    expect(formatPoints(-0.0156)).toBe('-1,6\u00a0p.\u00a0b.');
    expect(formatPoints(0)).toBe('0,0\u00a0p.\u00a0b.');
  });
});
