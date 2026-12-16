import { ChartMarker, groupMarkers } from './markers';

describe('groupMarkers', () => {
  const marker = (index: number): ChartMarker => ({ index, label: `M${String(index)}`, amount: index });

  it("joins markers within the gap of a group's first one and places the group in their middle", () => {
    const groups = groupMarkers(
      [
        { marker: marker(3), x: 130 },
        { marker: marker(1), x: 100 },
        { marker: marker(2), x: 118 },
        { marker: marker(4), x: 300 },
      ],
      24,
    );

    expect(groups.map((group) => [group.markers.map((item) => item.index), group.x])).toEqual([
      [[1, 2], 109],
      [[3], 130],
      [[4], 300],
    ]);
  });
});
