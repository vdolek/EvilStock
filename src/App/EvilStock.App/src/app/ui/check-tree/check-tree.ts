import { Component, computed, input, model, signal } from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

/** A branch holds `children`; a leaf has none and its `id` is what is checked. */
export interface CheckTreeNode {
  id: string;
  label: string;
  icon: IconName;
  children?: readonly CheckTreeNode[];
}

export type CheckState = 'checked' | 'mixed' | 'unchecked';

export function leafIds(nodes: readonly CheckTreeNode[]): string[] {
  return nodes.flatMap((node) => (node.children ? leafIds(node.children) : [node.id]));
}

/** Checked when every leaf below is, unchecked when none is, mixed otherwise. */
export function checkState(nodes: readonly CheckTreeNode[], checked: ReadonlySet<string>): CheckState {
  const leaves = leafIds(nodes);
  const count = leaves.filter((id) => checked.has(id)).length;
  if (count === 0) return 'unchecked';
  return count === leaves.length ? 'checked' : 'mixed';
}

/** Checks every leaf of `nodes` unless all are checked; then unchecks them. */
export function toggle(nodes: readonly CheckTreeNode[], checked: ReadonlySet<string>): Set<string> {
  const leaves = leafIds(nodes);
  const next = new Set(checked);
  const all = leaves.every((id) => checked.has(id));
  for (const id of leaves) {
    if (all) next.delete(id);
    else next.add(id);
  }
  return next;
}

/** The nodes whose label, or an ancestor's label, holds `query`, ignoring case and accents, with their ancestors. */
export function filterNodes(nodes: readonly CheckTreeNode[], query: string): readonly CheckTreeNode[] {
  const wanted = fold(query.trim());
  if (!wanted) return nodes;
  return nodes.flatMap((node) => {
    if (fold(node.label).includes(wanted)) return [node];
    const children = node.children ? filterNodes(node.children, query) : [];
    return children.length > 0 ? [{ ...node, children }] : [];
  });
}

function fold(text: string): string {
  return text
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLocaleLowerCase('cs');
}

interface Row {
  node: CheckTreeNode;
  depth: number;
}

function visibleRows(nodes: readonly CheckTreeNode[], collapsed: ReadonlySet<string>, depth = 0): Row[] {
  return nodes.flatMap((node) => [
    { node, depth },
    ...(node.children && !collapsed.has(node.id) ? visibleRows(node.children, collapsed, depth + 1) : []),
  ]);
}

/**
 * A tree of checkboxes under an "all" row; a branch checks or unchecks every leaf below it and folds away. Up to
 * three levels below the "all" row are indented.
 */
@Component({
  selector: 'app-check-tree',
  imports: [Icon],
  templateUrl: './check-tree.html',
  styleUrl: './check-tree.css',
})
export class CheckTree {
  readonly nodes = input.required<readonly CheckTreeNode[]>();
  readonly allLabel = input.required<string>();
  readonly checked = model.required<ReadonlySet<string>>();

  protected readonly collapsed = signal<ReadonlySet<string>>(new Set());
  protected readonly rows = computed(() => visibleRows(this.nodes(), this.collapsed()));

  protected state(nodes: readonly CheckTreeNode[]): CheckState {
    return checkState(nodes, this.checked());
  }

  protected toggle(nodes: readonly CheckTreeNode[]): void {
    this.checked.set(toggle(nodes, this.checked()));
  }

  protected toggleCollapsed(id: string): void {
    this.collapsed.update((collapsed) => {
      const next = new Set(collapsed);
      if (!next.delete(id)) next.add(id);
      return next;
    });
  }
}
