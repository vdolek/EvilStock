/** The ring paths of the values around (0, 0), clockwise from the top; a value of none or below draws nothing. */
export function arcs(values: readonly number[], outer: number, inner: number): string[] {
  const total = values.reduce((sum, value) => sum + Math.max(value, 0), 0);
  let start = 0;
  return values.map((value) => {
    if (value <= 0 || total <= 0) return '';
    const sweep = (value / total) * 2 * Math.PI;
    const end = start + sweep;
    // One arc cannot close a full circle, so the whole ring is two halves.
    const path =
      sweep >= 2 * Math.PI - 1e-9
        ? ring(start, start + Math.PI, outer, inner) + ring(start + Math.PI, end, outer, inner)
        : ring(start, end, outer, inner);
    start = end;
    return path;
  });
}

function ring(start: number, end: number, outer: number, inner: number): string {
  const large = end - start > Math.PI ? '1' : '0';
  const r = String(outer);
  const q = String(inner);
  return (
    `M${point(outer, start)} A${r},${r} 0 ${large} 1 ${point(outer, end)} ` +
    `L${point(inner, end)} A${q},${q} 0 ${large} 0 ${point(inner, start)} Z`
  );
}

function point(radius: number, angle: number): string {
  return `${String(round(radius * Math.sin(angle)))},${String(round(-radius * Math.cos(angle)))}`;
}

function round(value: number): number {
  return Math.round(value * 100) / 100 + 0;
}
