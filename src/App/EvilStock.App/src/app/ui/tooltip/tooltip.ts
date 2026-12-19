import { DOCUMENT, DestroyRef, Directive, ElementRef, afterRenderEffect, inject, input, signal } from '@angular/core';
import { createTooltipLayer, placeTooltip } from './tooltip-layer';

let nextTooltipId = 0;

export interface TooltipContent {
  text: string;
  heading?: string;
  /** The text is an amount or a quantity: blurred in the private mode. */
  private?: boolean;
}

/**
 * A short explanation of `host` with an arrow towards it: shows on hover, focus and a press, closes on leaving, Esc or
 * a press elsewhere. While `content` gives nothing, there is no tooltip. The host names it as its description. Created
 * in an injection context; the styles are in `src/styles/tooltip.css`.
 */
export class TooltipControl {
  readonly open = signal(false);
  private readonly id = `tooltip-${String(nextTooltipId++)}`;

  constructor(
    private readonly host: HTMLElement,
    content: () => TooltipContent | undefined,
  ) {
    const document = inject(DOCUMENT);
    const { tip, pointer } = createTooltipLayer(document);
    tip.id = this.id;
    // The top layer keeps it above a modal dialog.
    tip.popover = 'manual';

    const show = (): void => {
      this.open.set(true);
    };
    const hide = (): void => {
      this.open.set(false);
    };
    const listeners: [EventTarget, string, (event: Event) => void][] = [
      [host, 'mouseenter', show],
      [
        host,
        'mouseleave',
        () => {
          if (host.ownerDocument.activeElement !== host) hide();
        },
      ],
      [host, 'focus', show],
      [host, 'blur', hide],
      [host, 'click', show],
      [
        document,
        'keydown',
        (event) => {
          if (event instanceof KeyboardEvent && event.key === 'Escape') hide();
        },
      ],
      [
        document,
        'pointerdown',
        (event) => {
          if (event.target instanceof Node && !host.contains(event.target)) hide();
        },
      ],
    ];
    for (const [target, type, listener] of listeners) target.addEventListener(type, listener);
    inject(DestroyRef).onDestroy(() => {
      for (const [target, type, listener] of listeners) target.removeEventListener(type, listener);
      tip.remove();
    });

    afterRenderEffect((onCleanup) => {
      // Read first, so that a content depending on the layout is asked again when the tooltip opens.
      const open = this.open();
      const shown = content();
      this.describe(shown !== undefined);
      if (shown) {
        tip.replaceChildren(
          ...(shown.heading ? [Object.assign(document.createElement('strong'), { textContent: shown.heading })] : []),
          Object.assign(document.createElement('span'), {
            textContent: shown.text,
            className: shown.private ? 'private-value' : '',
          }),
          pointer,
        );
      }
      const visible = shown !== undefined && open;
      tip.hidden = !visible;
      if (!visible) return;
      tip.showPopover();
      const stop = placeTooltip(this.host, tip, pointer);
      onCleanup(() => {
        stop();
        if (tip.isConnected) tip.hidePopover();
      });
    });
  }

  private describe(described: boolean): void {
    const ids = new Set((this.host.getAttribute('aria-describedby') ?? '').split(' ').filter(Boolean));
    if (described === ids.has(this.id)) return;
    if (described) ids.add(this.id);
    else ids.delete(this.id);
    if (ids.size > 0) this.host.setAttribute('aria-describedby', [...ids].join(' '));
    else this.host.removeAttribute('aria-describedby');
  }
}

/** A `TooltipControl` with the text given in the template; an empty text gives no tooltip. */
@Directive({ selector: '[appTooltip]' })
export class Tooltip {
  readonly text = input.required<string>({ alias: 'appTooltip' });
  readonly tooltipHeading = input<string>();
  /** The text is an amount or a quantity: blurred in the private mode. */
  readonly tooltipPrivate = input(false);
  /** The tooltip shows only while the host does not show its text, as a full label beside a short one. */
  readonly tooltipUnlessShown = input(false);
  /** Shown instead of the text while set; a busy `appButton` sets it. */
  readonly replacement = signal<string | undefined>(undefined);

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  readonly control = new TooltipControl(this.host, () => {
    const replacement = this.replacement();
    if (replacement !== undefined) return { text: replacement };
    const text = this.text();
    // A browser always has innerText; jsdom has none.
    const rendered = this.host.innerText as string | undefined;
    if (this.tooltipUnlessShown() && rendered?.includes(text)) return undefined;
    return text ? { text, heading: this.tooltipHeading(), private: this.tooltipPrivate() } : undefined;
  });
}
