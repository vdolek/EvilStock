import { formatCurrencyUnitPrice, formatQuantity, formatUnitPrice } from './format';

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
    expect(formatUnitPrice(1451.23)).toBe('1\u00a0451 Kč');
    expect(formatUnitPrice(84.374)).toBe('84,37 Kč');
    expect(formatUnitPrice(0.40123)).toBe('0,4012 Kč');
  });
});

describe('formatCurrencyUnitPrice', () => {
  it('keeps two decimals and four significant digits below that', () => {
    expect(formatCurrencyUnitPrice(3, 'EUR')).toBe('3,00 EUR');
    expect(formatCurrencyUnitPrice(60.8213, 'EUR')).toBe('60,82 EUR');
    expect(formatCurrencyUnitPrice(0.40123, 'USD')).toBe('0,4012 USD');
  });
});
