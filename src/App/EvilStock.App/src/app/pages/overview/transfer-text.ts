import { Component, computed, input } from '@angular/core';
import { Private } from '../../ui/private/private';
import { describeTransfer } from './transfer-decision';
import type { DescribedTransfer } from './transfer-decision';

/** A transfer in words, with its quantity and value blurred in the private mode, and an optional ending. */
@Component({
  selector: 'app-transfer-text',
  imports: [Private],
  template: `{{ words().lead }} <span appPrivate>{{ words().quantity }}</span>
    @if (words().value; as value) {
      · <span appPrivate>{{ value }}</span>
    }
    {{ ending() }}`,
})
export class TransferText {
  readonly transfer = input.required<DescribedTransfer>();
  readonly ending = input('');

  protected readonly words = computed(() => describeTransfer(this.transfer()));
}
