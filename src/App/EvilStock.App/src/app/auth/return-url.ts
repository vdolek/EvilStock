/** The query that brings the sign-in page back to `url`; the home page needs none. */
export function returnQuery(url: string): Record<string, string> {
  return url === '/' || url.startsWith('/login') ? {} : { return: url };
}

/** The page to open after signing in: the `return` query when it is a path of this application, else home. */
export function returnTarget(value: string | null | undefined): string {
  return value?.startsWith('/') && !value.startsWith('//') && !value.startsWith('/\\') ? value : '/';
}
