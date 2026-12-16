/** An event on a chart's day: a label and an amount, shown as a mark under the chart. */
export interface ChartMarker {
  /** The index of the marker's day among the chart's days. */
  index: number;
  label: string;
  amount: number;
}

/** The markers of a chart with the words for them. */
export interface ChartMarkers {
  items: readonly ChartMarker[];
  /** What `count` markers are, such as "2 výběry". */
  title: (count: number) => string;
  formatAmount: (amount: number) => string;
}

/** Markers drawn as one mark, at the middle of the first and the last. */
export interface MarkerGroup {
  readonly markers: readonly ChartMarker[];
  readonly x: number;
}

/**
 * Groups markers by their position `x`: a marker within `gap` pixels of a group's first marker joins it. Markers keep
 * their order within a group.
 */
export function groupMarkers(placed: readonly { marker: ChartMarker; x: number }[], gap: number): MarkerGroup[] {
  const sorted = [...placed].sort((a, b) => a.x - b.x);
  const groups: { markers: ChartMarker[]; first: number; last: number }[] = [];
  for (const { marker, x } of sorted) {
    const group = groups.at(-1);
    if (group && x - group.first <= gap) {
      group.markers.push(marker);
      group.last = x;
    } else {
      groups.push({ markers: [marker], first: x, last: x });
    }
  }
  return groups.map((group) => ({ markers: group.markers, x: (group.first + group.last) / 2 }));
}
