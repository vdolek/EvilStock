import { convertToParamMap } from '@angular/router';
import { JournalGroup } from '../../api/generated/model';
import { listFilterParams, readListFilter } from './filter';

describe('transaction filter', () => {
  it('reads what it writes and leaves the defaults out', () => {
    const filter = {
      groups: new Set([JournalGroup.Sells, JournalGroup.Buys]),
      asset: 'isin-IE00BK5BQT80',
      search: 'vanguard',
      byDay: true,
    };
    const params = listFilterParams(filter);

    expect(params).toEqual({ kinds: 'buys,sells', asset: 'isin-IE00BK5BQT80', q: 'vanguard', days: 'grouped' });
    expect(readListFilter(convertToParamMap(params))).toEqual(filter);
    expect(listFilterParams({ groups: new Set(), byDay: false })).toEqual({
      kinds: null,
      asset: null,
      q: null,
      days: null,
    });
  });

  it('ignores an unknown group', () => {
    expect(readListFilter(convertToParamMap({ kinds: 'buys,unknown' })).groups).toEqual(new Set([JournalGroup.Buys]));
  });
});
