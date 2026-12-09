import { CheckTreeNode, checkState, toggle } from './check-tree';

const tree: CheckTreeNode[] = [
  {
    id: 'platform',
    label: 'Portu',
    icon: 'building-bank',
    children: [
      { id: 'a', label: 'Akciové', icon: 'folder' },
      { id: 'b', label: 'Dluhopisové', icon: 'folder' },
    ],
  },
  { id: 'c', label: 'Vlastní', icon: 'folder' },
];

describe('checkState', () => {
  it('is mixed with some leaves below checked', () => {
    expect(checkState(tree, new Set(['a']))).toBe('mixed');
  });

  it('is checked with every leaf below checked', () => {
    expect(checkState(tree, new Set(['a', 'b', 'c']))).toBe('checked');
  });

  it('is unchecked with no leaf below checked', () => {
    expect(checkState(tree, new Set(['x']))).toBe('unchecked');
  });
});

describe('toggle', () => {
  it('checks every leaf of a branch that is not all checked', () => {
    expect(toggle(tree.slice(0, 1), new Set(['a', 'c']))).toEqual(new Set(['a', 'b', 'c']));
  });

  it('unchecks every leaf of a branch that is all checked', () => {
    expect(toggle(tree.slice(0, 1), new Set(['a', 'b', 'c']))).toEqual(new Set(['c']));
  });
});
