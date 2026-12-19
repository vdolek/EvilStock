/** A scenario of a projection, whose colour marks its line and its row of the popup. */
export type ChartScenario = 'pessimistic' | 'realistic' | 'optimistic';

/**
 * A row of the day's popup; `trend` colours the text as a gain or a loss, `scenario` in the scenario's colour. `tone`
 * is the class of a dot's colour before the label, and `share` a percentage after an amount, readable in the private
 * mode.
 */
export interface ChartTooltipRow {
  label: string;
  text: string;
  trend?: number;
  scenario?: ChartScenario;
  tone?: string;
  share?: string;
}

const escapes: Record<string, string> = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };

function escape(text: string): string {
  return text.replace(/[&<>"']/g, (character) => escapes[character] ?? character);
}

/** The HTML of the day's popup; every given text is escaped. */
export function dayTooltip(day: string, rows: readonly ChartTooltipRow[], valueClass: string): string {
  const cells = rows
    .map((row) => {
      const trend = row.trend === undefined ? '' : row.trend > 0 ? ' gain' : row.trend < 0 ? ' loss' : '';
      const tone = row.scenario ? ` scenario scenario-${row.scenario}` : '';
      const dot = row.scenario
        ? `<span class="chart-dot${tone}"></span>`
        : row.tone
          ? `<span class="chart-dot ${escape(row.tone)}"></span>`
          : '';
      const label = `<span class="chart-label">${dot}${escape(row.label)}</span>`;
      if (row.share === undefined)
        return `${label}<span class="${valueClass}${trend}${tone}">${escape(row.text)}</span>`;
      return `${label}<span class="chart-value"><span class="private-value">${escape(row.text)}</span><span class="chart-share">${escape(row.share)}</span></span>`;
    })
    .join('');
  return `<div class="chart-tooltip"><span class="chart-day">${escape(day)}</span>${cells}<span class="tooltip-arrow"></span></div>`;
}
