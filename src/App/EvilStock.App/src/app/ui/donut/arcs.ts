/** The ring paths of the values around (0, 0), clockwise from the top; a value of none or below draws nothing. */
export function arcs(values: readonly number[], outer: number, inner: number): string[] {
  const total = values.reduce((sum, value) => sum + Math.max(value, 0), 0);
  let start = 0;
  return values.map((value) => {
    if (value <= 0 || total <= 0) return '';
    const end = start + (value / total) * 2 * Math.PI;
    const path = ring(start, end, outer, inner);
    start = end;
    return path;
  });
}

/** Past half a turn each edge is two arcs, so that an arc near a full turn keeps distinct ends. */
function ring(start: number, end: number, outer: number, inner: number): string {
  const turns = end - start > Math.PI ? [start, (start + end) / 2, end] : [start, end];
  const edge = (radius: number, angles: number[]) =>
    angles
      .slice(1)
      .map((angle) => `A${String(radius)},${String(radius)} 0 0 1 ${point(radius, angle)}`)
      .join(' ');
  const back = [...turns].reverse();
  const innerEdge = back
    .slice(1)
    .map((angle) => `A${String(inner)},${String(inner)} 0 0 0 ${point(inner, angle)}`)
    .join(' ');
  return `M${point(outer, start)} ${edge(outer, turns)} L${point(inner, end)} ${innerEdge} Z`;
}

function point(radius: number, angle: number): string {
  return `${String(round(radius * Math.sin(angle)))},${String(round(-radius * Math.cos(angle)))}`;
}

function round(value: number): number {
  return Math.round(value * 100) / 100 + 0;
}
