import { arcs } from './arcs';

describe('arcs', () => {
  it('splits the ring by the positive values clockwise from the top', () => {
    const [half, quarter, none, last] = arcs([2, 1, -1, 1], 10, 5);

    expect(half).toBe('M0,-10 A10,10 0 0 1 0,10 L0,5 A5,5 0 0 0 0,-5 Z');
    expect(quarter).toBe('M0,10 A10,10 0 0 1 -10,0 L-5,0 A5,5 0 0 0 0,5 Z');
    expect(none).toBe('');
    expect(last).toBe('M-10,0 A10,10 0 0 1 0,-10 L0,-5 A5,5 0 0 0 -5,0 Z');
  });

  it('draws a single value as the whole ring in two halves', () => {
    const [whole] = arcs([5], 10, 5);

    expect(whole.match(/M/g)).toHaveLength(2);
    expect(whole).toContain('A10,10 0 0 1 0,10');
    expect(whole).toContain('A10,10 0 0 1 0,-10');
  });
});
