import { formatMomentToSeconds } from '../ui/format';

/** What the dialog for an unexpected error knows of it: never a body, a header or a query string. */
export interface ErrorReport {
  readonly source: 'server' | 'browser';
  /** `500 Internal Server Error`, or `Name: message`. */
  readonly error: string;
  readonly traceId?: string | undefined;
  /** The method and the path of the failed request. */
  readonly request?: string;
  readonly page: string;
  readonly time: Date;
  readonly stack?: string | undefined;
}

export interface ReportRow {
  readonly label: string;
  readonly value: string;
  /** Shown in the fixed-width font. */
  readonly code: boolean;
}

const reasons: Partial<Record<number, string>> = {
  500: 'Internal Server Error',
  501: 'Not Implemented',
  502: 'Bad Gateway',
  503: 'Service Unavailable',
  504: 'Gateway Timeout',
  505: 'HTTP Version Not Supported',
  506: 'Variant Also Negotiates',
  507: 'Insufficient Storage',
  508: 'Loop Detected',
  510: 'Not Extended',
  511: 'Network Authentication Required',
};

export function statusText(status: number): string {
  const reason = reasons[status];
  return reason === undefined ? String(status) : `${String(status)} ${reason}`;
}

/** The `type` of a 5xx the API answers on purpose because an outside source is unavailable. */
export const sourceUnavailable = 'urn:evilstock:source-unavailable';

/** A Problem Details body, sent as text or parsed; an empty object for anything else. */
export function problemOf(body: unknown): { readonly type?: unknown; readonly traceId?: unknown } {
  const problem = typeof body === 'string' ? parsed(body) : body;
  return typeof problem === 'object' && problem !== null ? problem : {};
}

/** The trace id of a W3C `traceparent` or of 32 hex digits, from the `traceId` of a Problem Details body. */
export function traceIdOf(body: unknown): string | undefined {
  const { traceId } = problemOf(body);
  if (typeof traceId !== 'string') return undefined;
  return /^(?:[\da-f]{2}-([\da-f]{32})-[\da-f]{16}-[\da-f]{2}|([\da-f]{32}))$/.exec(traceId)?.slice(1).find(Boolean);
}

function parsed(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch {
    return undefined;
  }
}

/** The path alone, without the query string and the hash. */
export function pathOf(url: string): string {
  return new URL(url, 'http://localhost').pathname;
}

/**
 * The text with the query and the hash of every address in it cut off; `stack` keeps the line and column of a stack
 * trace.
 */
export function withoutAddressParameters(text: string, stack = false): string {
  return text.replace(/\S+/g, (word) => {
    // A hash counts only after a slash, and a question mark that ends a word or a sentence is not a query.
    const start = word.search(/\?(?=[^.])|(?<=\/.*)#(?=.)/);
    if (start < 0) return word;
    const position = stack ? /:\d+:\d+[),]*$/.exec(word)?.[0] : undefined;
    return word.slice(0, start) + (position ?? '');
  });
}

const browsers: readonly (readonly [string, RegExp])[] = [
  ['Edge', /(?:Edg|EdgA|EdgiOS)\/(\d+)/],
  ['Firefox', /(?:Firefox|FxiOS)\/(\d+)/],
  ['Chrome', /(?:Chrome|CriOS)\/(\d+)/],
  ['Safari', /Version\/(\d+)[\d.]* (?:Mobile\/\S+ )?Safari\//],
];

// Browsers built on Chrome name it too.
const otherBrowsers = /OPR\/|SamsungBrowser\/|YaBrowser\/|Vivaldi\//;

const systems: readonly (readonly [string, RegExp])[] = [
  ['Android', /Android/],
  ['iOS', /iPhone|iPad|iPod/],
  ['Windows', /Windows/],
  ['macOS', /Mac OS X/],
  ['Linux', /Linux/],
];

/** `Chrome 143, Windows`; an unknown browser is its whole user agent. */
export function browserName(userAgent: string): string {
  if (otherBrowsers.test(userAgent)) return userAgent;
  for (const [name, pattern] of browsers) {
    const version = pattern.exec(userAgent)?.[1];
    if (version === undefined) continue;
    const system = systems.find(([, sign]) => sign.test(userAgent))?.[0];
    return system === undefined ? `${name} ${version}` : `${name} ${version}, ${system}`;
  }
  return userAgent;
}

/** The rows of the details, a row left out when unknown. */
export function reportRows(report: ErrorReport, version: string | undefined, userAgent: string): ReportRow[] {
  const rows: [string, string | undefined, boolean][] = [
    ['Chyba', report.error, true],
    ['ID trasy', report.traceId, true],
    ['Požadavek', report.request, true],
    ['Stránka', report.page, true],
    ['Čas', formatMomentToSeconds(report.time), false],
    ['Verze', version, false],
    ['Prohlížeč', browserName(userAgent), false],
  ];
  return rows.flatMap(([label, value, code]) => (value ? [{ label, value, code }] : []));
}

/** The details as plain text, the stack trace last after an empty line. */
export function reportText(rows: readonly ReportRow[], stack: string | undefined): string {
  const lines = rows.map((row) => `${row.label}: ${row.value}`).join('\n');
  return stack ? `${lines}\n\n${stack}` : lines;
}
