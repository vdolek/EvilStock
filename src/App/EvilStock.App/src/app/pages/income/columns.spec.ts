import { forecastStart, incomeSeries } from './columns';

const kinds = (dividends: number) => ({ dividends, interest: 1, staking: 2 });

describe('incomeSeries', () => {
  it('splits the income and the forecast into their own bars', () => {
    const series = incomeSeries([
      { actual: kinds(10) },
      { actual: kinds(20), forecast: kinds(5) },
      { forecast: kinds(30) },
    ]);

    const dividends = series.find((item) => item.name === 'Dividendy');
    const forecast = series.find((item) => item.name === 'Dividendy odhad');
    expect(dividends?.values).toEqual([10, 20, null]);
    expect(forecast?.values).toEqual([null, 5, 30]);
    expect(forecast?.hatched).toBe(true);
  });
});

describe('forecastStart', () => {
  it('is the first column of the forecast alone', () => {
    expect(
      forecastStart([{ actual: kinds(1) }, { actual: kinds(1), forecast: kinds(1) }, { forecast: kinds(1) }]),
    ).toBe(2);
    expect(forecastStart([{ actual: kinds(1) }])).toBeUndefined();
  });
});
