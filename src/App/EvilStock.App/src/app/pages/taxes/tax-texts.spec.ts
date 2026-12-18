import { filingPlace, formatHeld, formatHeldRange, warningGroups } from './tax-texts';

describe('tax texts', () => {
  it('places a row of the return or a kind of the § 10 table', () => {
    expect(filingPlace({ line: 'OtherBase', attachment: 2, row: '209', value: 0 })).toBe('Příloha 2 · ř. 209');
    expect(filingPlace({ line: 'CryptoIncome', attachment: 2, row: 'C', value: 0 })).toBe(
      'Příloha 2 · tabulka, druh C',
    );
  });

  it('groups the warnings by kind with three distinct items and a count of the rest', () => {
    const outflow = (day: string) => ({ kind: 'UnpairedOutflow' as const, symbol: 'BTC', accountName: 'Trezor', day });
    const groups = warningGroups([
      outflow('2026-01-02'),
      { kind: 'ProvisionalRate' },
      outflow('2026-01-03'),
      outflow('2026-01-03'),
      outflow('2026-01-04'),
      outflow('2026-01-05'),
      outflow('2026-01-06'),
    ]);

    expect(groups.map((group) => group.kind)).toEqual(['UnpairedOutflow', 'ProvisionalRate']);
    expect(groups[0].items).toEqual([
      'BTC · Trezor · 2. 1. 2026',
      'BTC · Trezor · 3. 1. 2026',
      'BTC · Trezor · 4. 1. 2026',
      'a 2 další',
    ]);
    expect(groups[1].items).toEqual([]);
  });

  it('writes a holding in whole years and months', () => {
    const held = (text: string) => text.replaceAll(' ', '\u00a0');
    expect(formatHeld(1095)).toBe(held('2 r 11 m'));
    expect(formatHeld(1096)).toBe(held('3 r 0 m'));
    expect(formatHeldRange(400, 1500)).toBe(`${held('1 r 1 m')} – ${held('4 r 1 m')}`);
    expect(formatHeldRange(400, 410)).toBe(held('1 r 1 m'));
  });
});
