/** The area between two lines of values by day, such as the range of a projection; none where a day has no value. */
export interface ChartBand {
  lower: readonly (number | null)[];
  upper: readonly (number | null)[];
}

/** The band's height above its lower line, which the chart stacks on it. */
export function bandHeights(band: ChartBand): (number | null)[] {
  return band.lower.map((lower, index) => {
    const upper = band.upper[index];
    return lower === null || upper === null ? null : upper - lower;
  });
}
