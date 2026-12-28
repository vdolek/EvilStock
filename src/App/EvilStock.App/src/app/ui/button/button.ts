import {
  ApplicationRef,
  DestroyRef,
  Directive,
  ElementRef,
  EnvironmentInjector,
  booleanAttribute,
  computed,
  createComponent,
  effect,
  inject,
  input,
  untracked,
} from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';
import { Tooltip, TooltipControl } from '../tooltip/tooltip';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'danger';

const busyText = 'Akce ještě probíhá, počkejte na její dokončení.';
const waitingText = 'Probíhá jiná akce, počkejte na její dokončení.';

/**
 * Styles a native `button` or `a` and puts its icon first inside it; every button carries one. A button without
 * text takes an `aria-label`. A busy button shows a spinner; a busy or waiting button ignores presses and says why in a
 * tooltip. It stays focusable, so `disabled` does not apply meanwhile. The styles are in `src/styles/button.css`.
 */
@Directive({
  selector: 'button[appButton], a[appButton]',
  host: {
    '[class]': "'button ' + variant()",
    '[class.small]': 'small()',
    '[class.icon-only]': 'iconOnly()',
    '[class.collapse-on-mobile]': 'collapseOnMobile()',
    '[attr.aria-busy]': 'busy() || null',
    '[attr.aria-disabled]': 'blocked() || null',
    '[attr.disabled]': "disabled() && !blocked() ? '' : null",
  },
})
export class Button {
  readonly icon = input.required<IconName>();
  readonly variant = input<ButtonVariant>('secondary');
  readonly small = input(false);
  readonly iconOnly = input(false);
  /** On mobile only the icon shows, framed; text in a `.collapsible` element hides. Needs an `aria-label`. */
  readonly collapseOnMobile = input(false);
  readonly busy = input(false);
  /** Another action runs that this button has to wait for. */
  readonly waiting = input(false);
  readonly disabled = input(false, { transform: booleanAttribute });

  protected readonly blocked = computed(() => this.busy() || this.waiting());
  private readonly reason = computed(() => {
    if (this.busy()) return busyText;
    return this.waiting() ? waitingText : undefined;
  });

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const iconElement = host.ownerDocument.createElement('app-icon');
    host.prepend(iconElement);

    // Created outside the host's view, so moving the host by content projection keeps the icon inside it.
    const iconRef = createComponent(Icon, {
      environmentInjector: inject(EnvironmentInjector),
      hostElement: iconElement,
    });
    // A button created at the bootstrap has its icon checked before the effect below runs, and `name` is required.
    iconRef.setInput('name', 'loader-2');
    const applicationRef = inject(ApplicationRef);
    applicationRef.attachView(iconRef.hostView);
    inject(DestroyRef).onDestroy(() => {
      iconRef.destroy();
    });

    effect(() => {
      iconRef.setInput('name', this.busy() ? 'loader-2' : this.icon());
      iconElement.classList.toggle('spin', this.busy());
    });

    const tooltip = inject(Tooltip, { self: true, optional: true });
    const control =
      tooltip?.control ??
      new TooltipControl(host, () => {
        const reason = this.reason();
        return reason === undefined ? undefined : { text: reason };
      });
    effect(() => {
      const reason = this.reason();
      untracked(() => {
        tooltip?.replacement.set(reason);
        // The press that started the action does not open the tooltip; hovering or pressing again does.
        if (reason !== undefined) control.open.set(false);
      });
    });

    // Runs before the template's own listeners, so a press while blocked reaches none of them.
    host.addEventListener(
      'click',
      (event) => {
        if (!this.blocked()) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        control.open.set(true);
      },
      { capture: true },
    );
  }
}
