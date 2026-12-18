import type { ShareTaxYearSetting } from '../../api/generated/model';
import { ShareTaxMethod } from '../../api/generated/model';

const rate = new Intl.NumberFormat('cs-CZ', { style: 'percent', minimumFractionDigits: 2, maximumFractionDigits: 2 });

export const methodNames: Readonly<Record<ShareTaxMethod, string>> = {
  [ShareTaxMethod.Business]: 'Podnikání (OSVČ)',
  [ShareTaxMethod.Employment]: 'Zaměstnání',
  [ShareTaxMethod.Custom]: 'Vlastní sazba',
};

/** A marginal rate as a fraction, with two decimals: `45,81 %`. */
export function formatRatePercent(value: number): string {
  return rate.format(value);
}

/** A percentage from 0 to 100 with a decimal comma or point and at most 3 decimals, or undefined. */
export function parsePercent(text: string): number | undefined {
  const value = text.replace(/\s/g, '').replace(',', '.');
  if (!/^\d+(?:\.\d{1,3})?$/.test(value)) return undefined;
  const number = Number(value);
  return number <= 100 ? number : undefined;
}

/** The marginal rate as a fraction, as the server computes it. */
export function marginal(setting: ShareTaxYearSetting): number {
  if (setting.method === ShareTaxMethod.Custom) return setting.incomeTaxRate / 100;
  const social = setting.aboveSocialMaximum ? 0 : (setting.socialRate * setting.socialBase) / 100;
  return (setting.incomeTaxRate + social + (setting.healthRate * setting.healthBase) / 100) / 100;
}
