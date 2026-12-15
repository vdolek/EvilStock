import { highlightParts } from './highlight';

describe('highlightParts', () => {
  it('marks the part that matches, ignoring case and diacritics', () => {
    expect(highlightParts('Zaměstnanecké', 'ZAME')).toEqual([
      { text: 'Zamě', match: true },
      { text: 'stnanecké', match: false },
    ]);
  });

  it('marks every match inside the text', () => {
    expect(highlightParts('meme krypto Krypto', 'kry')).toEqual([
      { text: 'meme ', match: false },
      { text: 'kry', match: true },
      { text: 'pto ', match: false },
      { text: 'Kry', match: true },
      { text: 'pto', match: false },
    ]);
  });

  it('marks nothing without a query or a match', () => {
    expect(highlightParts('Fintech koš', ' ')).toEqual([{ text: 'Fintech koš', match: false }]);
    expect(highlightParts('Fintech koš', 'xyz')).toEqual([{ text: 'Fintech koš', match: false }]);
  });
});
