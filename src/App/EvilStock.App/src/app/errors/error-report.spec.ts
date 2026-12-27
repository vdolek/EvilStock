import {
  browserName,
  pathOf,
  reportRows,
  reportText,
  statusText,
  traceIdOf,
  withoutAddressParameters,
} from './error-report';

const trace = '0af7651916cd43dd8448eb211c80319c';

describe('error report', () => {
  it('takes the trace id of a traceparent or of 32 hex digits', () => {
    expect(traceIdOf({ traceId: `00-${trace}-b7ad6b7169203331-01` })).toBe(trace);
    expect(traceIdOf(JSON.stringify({ traceId: trace }))).toBe(trace);
  });

  it('takes no other trace id', () => {
    for (const body of [null, undefined, '<html>', {}, { traceId: 42 }, { traceId: '0HN4:00000001' }])
      expect(traceIdOf(body)).toBeUndefined();
  });

  it('keeps the path alone, without the query string and the hash', () => {
    expect(pathOf('/api/assets/128?key=secret#part')).toBe('/api/assets/128');
    expect(pathOf('https://example.com/api/assets?q=1')).toBe('/api/assets');
  });

  it('cuts the query and the hash off every address in a text', () => {
    const texts: Record<string, string> = {
      "no /a?q=O'Novak here": 'no /a here',
      'no api/a?k=v here': 'no api/a here',
      'https://u/a(1)?k=v': 'https://u/a(1)',
      '/x?at=10:30:00': '/x',
      'at /x#part': 'at /x',
      'What happened? Nothing.': 'What happened? Nothing.',
    };

    for (const [text, cut] of Object.entries(texts)) expect(withoutAddressParameters(text)).toBe(cut);
  });

  it('keeps the line and the column of a stack trace', () => {
    expect(withoutAddressParameters("at x (https://u/a.js?q=O'Novak&at=10:30:00:4:13)", true)).toBe(
      'at x (https://u/a.js:4:13)',
    );
  });

  it('names a status with its reason phrase', () => {
    expect(statusText(500)).toBe('500 Internal Server Error');
    expect(statusText(599)).toBe('599');
  });

  it('names the browser and the system', () => {
    const agents: Record<string, string> = {
      'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36':
        'Chrome 143, Windows',
      'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36 Edg/143.0.0.0':
        'Edge 143, Windows',
      'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.2 Safari/605.1.15':
        'Safari 18, macOS',
      'Mozilla/5.0 (iPhone; CPU iPhone OS 18_2 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.2 Mobile/15E148 Safari/604.1':
        'Safari 18, iOS',
      'Mozilla/5.0 (X11; Linux x86_64; rv:146.0) Gecko/20100101 Firefox/146.0': 'Firefox 146, Linux',
      'Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Mobile Safari/537.36':
        'Chrome 143, Android',
    };

    for (const [agent, name] of Object.entries(agents)) expect(browserName(agent)).toBe(name);
  });

  it('leaves an unknown browser as its user agent', () => {
    const opera = 'Mozilla/5.0 (Windows NT 10.0) Chrome/143.0.0.0 Safari/537.36 OPR/120.0.0.0';

    expect(browserName(opera)).toBe(opera);
    expect(browserName('curl/8.0')).toBe('curl/8.0');
  });

  it('writes the known rows as lines, the stack last after an empty line', () => {
    const rows = reportRows(
      { source: 'browser', error: 'TypeError: x', page: '/taxes', time: new Date(2026, 11, 27, 23, 4, 12) },
      undefined,
      'curl/8.0',
    );

    expect(reportText(rows, 'at x (main.js:1:2)')).toBe(
      'Chyba: TypeError: x\nStránka: /taxes\nČas: 27. 12. 2026 23:04:12\nProhlížeč: curl/8.0\n\nat x (main.js:1:2)',
    );
  });
});
