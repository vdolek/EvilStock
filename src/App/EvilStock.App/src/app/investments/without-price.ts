import { formatCount, plural } from '../ui/format';

export function selectionWithoutPrice(symbols: readonly string[]): string {
  const count = symbols.length;
  return `${formatCount(count)} ${plural(count, 'aktivum výběru nemá', 'aktiva výběru nemají', 'aktiv výběru nemá')} cenu.`;
}
