import { sortRows, toggleSort } from './sort';

describe('sortRows', () => {
  const rows = [
    { name: 'Šetření', value: 10 },
    { name: 'Akcie', value: null },
    { name: 'Cesta', value: 30 },
    { name: 'Dluhopisy', value: 10 },
  ];

  it('orders numbers in both directions and keeps rows without a value last', () => {
    expect(sortRows(rows, 'descending', (row) => row.value).map((row) => row.name)).toEqual([
      'Cesta',
      'Šetření',
      'Dluhopisy',
      'Akcie',
    ]);
    expect(sortRows(rows, 'ascending', (row) => row.value).map((row) => row.name)).toEqual([
      'Šetření',
      'Dluhopisy',
      'Cesta',
      'Akcie',
    ]);
  });

  it('orders texts by Czech collation', () => {
    expect(sortRows(rows, 'ascending', (row) => row.name).map((row) => row.name)).toEqual([
      'Akcie',
      'Cesta',
      'Dluhopisy',
      'Šetření',
    ]);
  });
});

describe('toggleSort', () => {
  it('starts another column in its first direction and reverses the same column', () => {
    const byValue = toggleSort(undefined, 'value', 'descending');
    expect(byValue).toEqual({ column: 'value', direction: 'descending' });
    expect(toggleSort(byValue, 'value', 'descending')).toEqual({ column: 'value', direction: 'ascending' });
    expect(toggleSort(byValue, 'name', 'ascending')).toEqual({ column: 'name', direction: 'ascending' });
  });
});
