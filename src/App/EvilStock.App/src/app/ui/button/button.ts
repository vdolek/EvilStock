import {
  ApplicationRef,
  DestroyRef,
  Directive,
  ElementRef,
  EnvironmentInjector,
  createComponent,
  effect,
  inject,
  input,
} from '@angular/core';
import { Icon } from '../icon/icon';
import { IconName } from '../icon/icons';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'danger';

/**
 * Styles a native `button` or `a` and puts its icon first inside it; every button carries one. A button without
 * text takes an `aria-label`. The styles are in `src/styles/button.css`.
 */
@Directive({
  selector: 'button[appButton], a[appButton]',
  host: {
    '[class]': "'button ' + variant()",
    '[class.small]': 'small()',
    '[class.icon-only]': 'iconOnly()',
    '[class.collapse-on-mobile]': 'collapseOnMobile()',
    '[attr.aria-busy]': 'busy() || null',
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

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const iconElement = host.ownerDocument.createElement('app-icon');
    host.prepend(iconElement);

    // Created outside the host's view, so moving the host by content projection keeps the icon inside it.
    const iconRef = createComponent(Icon, {
      environmentInjector: inject(EnvironmentInjector),
      hostElement: iconElement,
    });
    const applicationRef = inject(ApplicationRef);
    applicationRef.attachView(iconRef.hostView);
    inject(DestroyRef).onDestroy(() => {
      iconRef.destroy();
    });

    effect(() => {
      iconRef.setInput('name', this.busy() ? 'loader-2' : this.icon());
      iconElement.classList.toggle('spin', this.busy());
    });
  }
}
