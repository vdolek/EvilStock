import { dayTooltip } from './tooltip-html';

describe('dayTooltip', () => {
  it('escapes every given text', () => {
    const html = dayTooltip(
      '<b>1. 1.</b>',
      [{ label: '<i>A&B</i>', text: '"1"', tone: "x' onclick='y", share: '<5 %>' }],
      'chart-value',
    );

    expect(html).not.toContain('<b>');
    expect(html).not.toContain('<i>');
    expect(html).not.toContain("x' onclick");
    expect(html).toContain('&lt;i&gt;A&amp;B&lt;/i&gt;');
    expect(html).toContain('&quot;1&quot;');
    expect(html).toContain('&lt;5 %&gt;');
  });
});
