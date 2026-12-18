import { Component, computed, inject, input } from '@angular/core';
import { IconName } from '../icon/icons';
import { Segmented, SegmentedOption } from '../segmented/segmented';
import { PrivacyMode, PrivateMode } from './private-mode';

/** The label and icon of each private mode. */
export const privacyChoices: Record<PrivacyMode, { label: string; icon: IconName }> = {
  off: { label: 'Vypnuto', icon: 'eye' },
  blur: { label: 'Rozmazat', icon: 'blur' },
  sample: { label: 'Upravit', icon: 'masks-theater' },
};

const options: readonly SegmentedOption<PrivacyMode>[] = (['off', 'blur', 'sample'] as const).map((mode) => ({
  value: mode,
  ...privacyChoices[mode],
}));

const hints: Record<PrivacyMode, string> = {
  off: 'Částky jsou vidět.',
  blur: 'Rozmaže částky, množství mincí a kusy akcií; procenta zůstanou.',
  sample:
    'Částky, množství mincí a kusy akcií vynásobí náhodným číslem, které se vylosuje při každém zapnutí. ' +
    'Procenta a ceny za kus zůstanou skutečné a výpočty sedí.',
};

/** The choice of the private mode, with a hint on the chosen mode where `hint` is set. */
@Component({
  selector: 'app-privacy-choice',
  imports: [Segmented],
  template: `<app-segmented
      label="Soukromý režim"
      [options]="options"
      [iconOnly]="iconOnly()"
      [value]="privateMode.mode()"
      (valueChange)="privateMode.choose($event)"
    />
    @if (hint()) {
      <p class="hint">{{ hintText() }} Pamatuje si ho toto zařízení.</p>
    }`,
  styleUrl: './privacy-choice.css',
})
export class PrivacyChoice {
  readonly iconOnly = input(false);
  readonly hint = input(false);

  protected readonly privateMode = inject(PrivateMode);
  protected readonly options = options;
  protected readonly hintText = computed(() => hints[this.privateMode.mode()]);
}
