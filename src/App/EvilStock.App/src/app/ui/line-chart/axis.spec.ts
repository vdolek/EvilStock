import { axisLabels, columnLabels } from './axis';

function days(from: string, count: number): string[] {
  const start = Date.parse(from);
  return Array.from({ length: count }, (_, index) => new Date(start + index * 86_400_000).toISOString().slice(0, 10));
}

const shown = (labels: string[]) => labels.filter((label) => label !== '');

function monthEnds(fromYear: number, months: number): string[] {
  return Array.from({ length: months }, (_, index) =>
    new Date(Date.UTC(fromYear, index + 1, 0)).toISOString().slice(0, 10),
  );
}

describe('axisLabels', () => {
  it('labels the first end of a month in each year of a series by months', () => {
    expect(shown(axisLabels(monthEnds(2022, 48)))).toEqual(['2023', '2024', '2025']);
  });

  it('labels every fifth year of a series by months over more than 25 years', () => {
    expect(shown(axisLabels(monthEnds(2022, 12 * 34)))).toEqual([
      '2025',
      '2030',
      '2035',
      '2040',
      '2045',
      '2050',
      '2055',
    ]);
  });

  it('labels about eight days by day and month in a short range', () => {
    expect(shown(axisLabels(days('2026-11-01', 30)))).toEqual([
      '1. 11.',
      '5. 11.',
      '9. 11.',
      '13. 11.',
      '17. 11.',
      '21. 11.',
      '25. 11.',
      '29. 11.',
    ]);
  });

  it('labels the first of each month in a year', () => {
    expect(shown(axisLabels(days('2026-01-01', 365)))).toEqual([
      'led',
      'úno',
      'bře',
      'dub',
      'kvě',
      'čvn',
      'čvc',
      'srp',
      'zář',
      'říj',
      'lis',
      'pro',
    ]);
  });

  it('labels the years and the quarters in between in a few years', () => {
    expect(shown(axisLabels(days('2024-01-01', 732)))).toEqual([
      '2024',
      'dub',
      'čvc',
      'říj',
      '2025',
      'dub',
      'čvc',
      'říj',
      '2026',
    ]);
  });

  it('labels only the years in a long range', () => {
    expect(shown(axisLabels(days('2020-01-01', 2200)))).toEqual([
      '2020',
      '2021',
      '2022',
      '2023',
      '2024',
      '2025',
      '2026',
    ]);
  });
});

describe('columnLabels', () => {
  const columns = (from: string, count: number) =>
    Array.from({ length: count }, (_, index) => {
      const [year = 0, month = 1] = from.split('-').map(Number);
      const moment = new Date(Date.UTC(year, month - 1 + index, 1));
      return { from: moment.toISOString().slice(0, 10) };
    });

  it('labels every month of up to fourteen', () => {
    expect(columnLabels(columns('2026-11-01', 3))).toEqual(['lis', 'pro', 'led']);
  });

  it('labels the years of more months', () => {
    expect(shown(columnLabels(columns('2025-06-01', 20)))).toEqual(['2026', '2027']);
  });
});
