import { Component, computed, input, linkedSignal, model, untracked } from '@angular/core';
import { Highlight, fold } from '../highlight/highlight';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

/** A branch holds `children`; a leaf has none and its `id` is what is checked. */
export interface CheckTreeNode {
  id: string;
  label: string;
  icon: IconName;
  /** A name the row does not show but a search finds it by. */
  also?: string;
  /** A short text at the right end of the row, such as a count. */
  detail?: string;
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

/** The nodes whose label or hidden name, or an ancestor's, holds `query`, ignoring case and accents, with their ancestors. */
export function filterNodes(nodes: readonly CheckTreeNode[], query: string): readonly CheckTreeNode[] {
  const wanted = fold(query.trim());
  if (!wanted) return nodes;
  return nodes.flatMap((node) => {
    if (fold(node.label).includes(wanted) || (node.also && fold(node.also).includes(wanted))) return [node];
    const children = node.children ? filterNodes(node.children, query) : [];
    return children.length > 0 ? [{ ...node, children }] : [];
  });
}

function allNodes(nodes: readonly CheckTreeNode[]): CheckTreeNode[] {
  return nodes.flatMap((node) => [node, ...(node.children ? allNodes(node.children) : [])]);
}

/** The branches with no checked leaf below them. */
function uncheckedBranches(nodes: readonly CheckTreeNode[], checked: ReadonlySet<string>): string[] {
  return nodes.flatMap((node) =>
    node.children
      ? [
          ...(checkState([node], checked) === 'unchecked' ? [node.id] : []),
          ...uncheckedBranches(node.children, checked),
        ]
      : [],
  );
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
 * A tree of checkboxes, under an "all" row when it has `allLabel`; a branch checks or unchecks every leaf below it and
 * folds away. Up to three levels below the top are indented. `query` narrows the tree as `filterNodes` does and shows
 * every branch unfolded; a branch still checks and shows the state of all its leaves.
 */
@Component({
  selector: 'app-check-tree',
  imports: [Highlight, Icon],
  templateUrl: './check-tree.html',
  styleUrl: './check-tree.css',
  host: { '[class.branched]': 'branched()' },
})
export class CheckTree {
  readonly nodes = input.required<readonly CheckTreeNode[]>();
  readonly allLabel = input<string>();
  readonly checked = model.required<ReadonlySet<string>>();
  /** The search that narrows the tree and that the labels highlight. */
  readonly query = input('');
  /** Starts, and returns after a search, with the branches folded that hold no checked leaf. */
  readonly folded = input(false);

  protected readonly collapsed = linkedSignal<boolean, ReadonlySet<string>>({
    source: () => this.query().trim() !== '',
    computation: (searching) =>
      untracked(() =>
        searching || !this.folded() ? new Set() : new Set(uncheckedBranches(this.nodes(), this.checked())),
      ),
  });
  private readonly shown = computed(() => filterNodes(this.nodes(), this.query()));
  /** Every node by its id, with all its children while a search hides some. */
  private readonly byId = computed(() => new Map(allNodes(this.nodes()).map((node) => [node.id, node])));
  protected readonly branched = computed(() => this.shown().some((node) => node.children));
  protected readonly rows = computed(() => visibleRows(this.shown(), this.collapsed()));

  protected state(nodes: readonly CheckTreeNode[]): CheckState {
    return checkState(this.whole(nodes), this.checked());
  }

  protected toggle(nodes: readonly CheckTreeNode[]): void {
    this.checked.set(toggle(this.whole(nodes), this.checked()));
  }

  private whole(nodes: readonly CheckTreeNode[]): readonly CheckTreeNode[] {
    return nodes.map((node) => this.byId().get(node.id) ?? node);
  }

  protected toggleCollapsed(id: string): void {
    this.collapsed.update((collapsed) => {
      const next = new Set(collapsed);
      if (!next.delete(id)) next.add(id);
      return next;
    });
  }
}
