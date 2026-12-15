import { Component, input } from '@angular/core';
import { Private } from '../../ui/private/private';
import type { TransferText as Text } from './transfer-decision';

/** A transfer in words, with its quantity and value blurred in the private mode, and an optional ending. */
@Component({
  selector: 'app-transfer-text',
  imports: [Private],
  template: `{{ text().lead }} <span appPrivate>{{ text().quantity }}</span>
    @if (text().value; as value) {
      · <span appPrivate>{{ value }}</span>
    }
    {{ ending() }}`,
})
export class TransferText {
  readonly text = input.required<Text>();
  readonly ending = input('');
}
