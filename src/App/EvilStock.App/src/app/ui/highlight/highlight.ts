import { Component, computed, input } from '@angular/core';

/** Lower case without diacritics, for a search that ignores both. */
export function fold(text: string): string {
  return text
    .normalize('NFD')
    .replace(/\p{Diacritic}/gu, '')
    .toLocaleLowerCase('cs');
}

export interface HighlightPart {
  text: string;
  match: boolean;
}

/** `text` cut into the parts that hold `query`, ignoring case and diacritics, and the parts between them. */
export function highlightParts(text: string, query: string): HighlightPart[] {
  const wanted = fold(query.trim());
  if (!wanted) return [{ text, match: false }];
  let folded = '';
  // The index in `text` of the character each folded character comes from, and the end of `text`.
  const origins: number[] = [];
  let index = 0;
  for (const char of text) {
    const part = fold(char);
    folded += part;
    origins.push(...Array.from({ length: part.length }, () => index));
    index += char.length;
  }
  origins.push(text.length);

  const parts: HighlightPart[] = [];
  let last = 0;
  for (let at = folded.indexOf(wanted); at !== -1; at = folded.indexOf(wanted, at + wanted.length)) {
    const start = origins[at];
    const end = origins[at + wanted.length];
    if (start > last) parts.push({ text: text.slice(last, start), match: false });
    parts.push({ text: text.slice(start, end), match: true });
    last = end;
  }
  if (last < text.length) parts.push({ text: text.slice(last), match: false });
  return parts;
}

/** A text with every part that holds the search marked. */
@Component({
  selector: 'app-highlight',
  template: `@for (part of parts(); track $index) {
    @if (part.match) {
      <mark>{{ part.text }}</mark>
    } @else {
      <span>{{ part.text }}</span>
    }
  }`,
  styleUrl: './highlight.css',
})
export class Highlight {
  readonly text = input.required<string>();
  readonly query = input.required<string>();

  protected readonly parts = computed(() => highlightParts(this.text(), this.query()));
}
