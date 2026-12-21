import { DOCUMENT, Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { EMPTY, Subject, catchError, concatMap } from 'rxjs';
import { SettingsService } from '../../api/generated/settings/settings.service';
import { PrivacyMode as StoredMode } from '../../api/generated/model';
import { Session } from '../../auth/session';
import { amountScale } from './amount-scale';

const modeKey = 'evilstock.private-mode';
const formerScaleKey = 'evilstock.private-scale';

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

const fromStored: Record<StoredMode, PrivacyMode> = { Off: 'off', Blur: 'blur', Sample: 'sample' };
const toStored: Record<PrivacyMode, StoredMode> = { off: 'Off', blur: 'Blur', sample: 'Sample' };

/**
 * The private mode, a setting of the user; the device keeps a copy to start with until the user's arrives. Every
 * load of the app and every switch to the sample amounts draws a new factor.
 */
@Injectable({ providedIn: 'root' })
export class PrivateMode {
  private readonly document = inject(DOCUMENT);
  private readonly session = inject(Session);
  private readonly settings = inject(SettingsService);
  private readonly storage = blockable(() => this.document.defaultView?.localStorage);

  private readonly current = signal<PrivacyMode>('off');
  private readonly scale = signal<number | undefined>(undefined);
  private readonly saves = new Subject<PrivacyMode>();
  private loadedFor: string | undefined;
  private choices = 0;

  readonly mode = this.current.asReadonly();
  readonly sample = computed(() => this.current() === 'sample');

  constructor() {
    blockable(() => this.storage?.removeItem(formerScaleKey));
    // One save at a time, so the server keeps the last choice.
    this.saves
      .pipe(concatMap((mode) => this.settings.savePrivacy({ mode: toStored[mode] }).pipe(catchError(() => EMPTY))))
      .subscribe();
    this.apply(this.storedMode());

    effect(() => {
      const mode = this.current();
      const scale = this.scale();
      this.document.documentElement.classList.toggle('private-mode', mode === 'blur');
      amountScale.set(mode === 'sample' && scale !== undefined ? scale : 1);
      blockable(() => {
        if (mode === 'off') this.storage?.removeItem(modeKey);
        else this.storage?.setItem(modeKey, mode);
      });
    });

    effect(() => {
      const email = this.session.user()?.email;
      if (email === undefined) this.loadedFor = undefined;
      else if (email !== this.loadedFor) {
        untracked(() => {
          this.load(email);
        });
      }
    });
  }

  /** Saves the mode as the user's; it applies at once even when the save fails. */
  choose(mode: PrivacyMode): void {
    if (mode === this.current()) return;
    this.choices++;
    this.apply(mode);
    this.saves.next(mode);
  }

  /** A choice made meanwhile wins over the loaded mode; a user who never saved one takes the device's. */
  private load(email: string): void {
    this.loadedFor = email;
    const choices = this.choices;
    this.settings.getSettings().subscribe({
      next: (settings) => {
        if (choices !== this.choices) return;
        if (settings.privacy) this.apply(fromStored[settings.privacy]);
        else if (this.current() !== 'off') this.saves.next(this.current());
      },
      error: ignore,
    });
  }

  private apply(mode: PrivacyMode): void {
    if (mode === this.current()) return;
    this.scale.set(mode === 'sample' ? drawScale(Math.random) : undefined);
    this.current.set(mode);
  }

  private storedMode(): PrivacyMode {
    const stored = blockable(() => this.storage?.getItem(modeKey));
    if (stored === 'on' || stored === 'blur') return 'blur';
    if (stored === 'sample') return 'sample';
    return 'off';
  }
}

/** A failed load or save leaves the mode as it is. */
function ignore(): void {
  // Nothing to do.
}

/** Runs a storage access the browser may refuse; the mode then lasts only for the page. */
function blockable<T>(access: () => T): T | undefined {
  try {
    return access();
  } catch {
    return undefined;
  }
}
