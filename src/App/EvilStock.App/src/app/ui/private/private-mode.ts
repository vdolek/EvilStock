import { DOCUMENT, Injectable, computed, effect, inject, signal } from '@angular/core';
import { amountScale } from './amount-scale';

const modeKey = 'evilstock.private-mode';
const scaleKey = 'evilstock.private-scale';

/** Off; `blur` blurs amounts, coin quantities and share counts; `sample` shows them multiplied by a random factor. */
export type PrivacyMode = 'off' | 'blur' | 'sample';

// The factor lies between 0.3 and 3 but not between 0.75 and 1.33, where the amounts would stay close to the real ones.
const lowest = Math.log(0.3);
const lowEnd = Math.log(0.75);
const highStart = Math.log(1.33);
const highest = Math.log(3);

/** A random factor of the sample amounts from `random` in [0, 1). */
export function drawScale(random: () => number): number {
  const low = lowEnd - lowest;
  const point = random() * (low + highest - highStart);
  return Math.exp(point < low ? lowest + point : highStart + point - low);
}

function validScale(text: string | null | undefined): number | undefined {
  const scale = Number(text);
  return text && Number.isFinite(scale) && scale > 0 ? scale : undefined;
}

/** The private mode and the factor of its sample amounts; the device remembers both. */
@Injectable({ providedIn: 'root' })
export class PrivateMode {
  private readonly document = inject(DOCUMENT);
  private readonly storage = blockable(() => this.document.defaultView?.localStorage);

  private readonly current = signal<PrivacyMode>(this.storedMode());
  private readonly scale = signal(this.storedScale());

  readonly mode = this.current.asReadonly();
  readonly sample = computed(() => this.current() === 'sample');

  constructor() {
    effect(() => {
      const mode = this.current();
      const scale = this.scale();
      this.document.documentElement.classList.toggle('private-mode', mode === 'blur');
      amountScale.set(mode === 'sample' && scale !== undefined ? scale : 1);
      blockable(() => {
        if (mode === 'off') this.storage?.removeItem(modeKey);
        else this.storage?.setItem(modeKey, mode);
        if (scale === undefined) this.storage?.removeItem(scaleKey);
        else this.storage?.setItem(scaleKey, String(scale));
      });
    });
  }

  /** Switching to the sample amounts draws a new factor. */
  choose(mode: PrivacyMode): void {
    if (mode === this.current()) return;
    this.scale.set(mode === 'sample' ? drawScale(Math.random) : undefined);
    this.current.set(mode);
  }

  private storedMode(): PrivacyMode {
    const stored = blockable(() => this.storage?.getItem(modeKey));
    if (stored === 'on' || stored === 'blur') return 'blur';
    if (stored === 'sample' && this.storedScale() !== undefined) return 'sample';
    return 'off';
  }

  private storedScale(): number | undefined {
    if (blockable(() => this.storage?.getItem(modeKey)) !== 'sample') return undefined;
    return validScale(blockable(() => this.storage?.getItem(scaleKey)));
  }
}

/** Runs a storage access the browser may refuse; the mode then lasts only for the page. */
function blockable<T>(access: () => T): T | undefined {
  try {
    return access();
  } catch {
    return undefined;
  }
}
