import type { ParamMap, Params } from '@angular/router';
import { JournalGroup } from '../../api/generated/model';

/** The filters of the transactions page as its address holds them; a missing part is the default. */
export interface ListFilter {
  /** The checked groups; none checked shows every group. */
  groups: ReadonlySet<JournalGroup>;
  asset?: string;
  search?: string;
  byDay: boolean;
}

const groups = Object.values(JournalGroup);

export function readListFilter(params: ParamMap): ListFilter {
  const listed = (params.get('kinds') ?? '').split(',');
  return {
    groups: new Set(groups.filter((group) => listed.includes(group.toLowerCase()))),
    asset: params.get('asset') ?? undefined,
    search: params.get('q') ?? undefined,
    byDay: params.get('days') === 'grouped',
  };
}

/** The query of the filters: a default leaves its parameter out. */
export function listFilterParams(filter: ListFilter): Params {
  return {
    kinds:
      filter.groups.size > 0
        ? groups
            .filter((group) => filter.groups.has(group))
            .map((group) => group.toLowerCase())
            .join(',')
        : null,
    asset: filter.asset ?? null,
    q: filter.search ?? null,
    days: filter.byDay ? 'grouped' : null,
  };
}
