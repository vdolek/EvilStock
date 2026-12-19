import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { form, FormField, FormRoot, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { ShareTaxYearsService } from '../../api/generated';
import type { ShareTaxYearSetting } from '../../api/generated/model';
import { ShareTaxMethod } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { Field } from '../../ui/field/field';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Segmented } from '../../ui/segmented/segmented';
import type { SegmentedOption } from '../../ui/segmented/segmented';
import { Switch } from '../../ui/switch/switch';
import { formatTaxRate } from '../../ui/format';
import { marginal, methodNames, parsePercent } from './share-tax';

interface RateForm {
  year: string;
  incomeTaxRate: string;
  socialRate: string;
  socialBase: string;
  healthRate: string;
  healthBase: string;
}

const firstYear = 2000;
const percentMessage = 'Zadejte 0 až 100 s nejvýš 3 desetinnými místy.';

const methods: readonly SegmentedOption<ShareTaxMethod>[] = Object.values(ShareTaxMethod).map((method) => ({
  value: method,
  label: methodNames[method],
}));

function text(value: number): string {
  return String(value).replace('.', ',');
}

/** Sets or deletes how the grants of a year are taxed. */
@Component({
  selector: 'app-share-tax-dialog',
  imports: [Alert, Button, Dialog, Field, FormField, FormRoot, InputFrame, Segmented, Switch],
  templateUrl: './share-tax-dialog.html',
  styleUrl: './share-tax-dialog.css',
})
export class ShareTaxDialog {
  private readonly years = inject(ShareTaxYearsService);

  readonly open = model(false);
  readonly accountId = input.required<string>();
  readonly accountName = input.required<string>();
  /** The year edited; none when a year is added. */
  readonly year = input<number>();
  /** What the year has set; none for a new year. */
  readonly setting = input<ShareTaxYearSetting>();
  readonly defaults = input.required<readonly ShareTaxYearSetting[]>();
  /** The years already set, which a new year may not repeat. */
  readonly takenYears = input<readonly number[]>([]);
  /** After a save or a delete. */
  readonly changed = output();

  protected readonly methods = methods;
  protected readonly method = signal<ShareTaxMethod>(ShareTaxMethod.Business);
  protected readonly custom = computed(() => this.method() === ShareTaxMethod.Custom);
  protected readonly aboveMaximum = signal(false);
  protected readonly deleting = signal(false);
  protected readonly failed = signal<string | undefined>(undefined);

  private readonly model = signal<RateForm>({
    year: '',
    incomeTaxRate: '',
    socialRate: '',
    socialBase: '',
    healthRate: '',
    healthBase: '',
  });

  protected readonly form = form(
    this.model,
    (path) => {
      validate(path.year, ({ value }) => {
        if (this.year() !== undefined) return undefined;
        const year = Number(value());
        const last = new Date().getFullYear() + 1;
        if (!/^\d{4}$/.test(value()) || year < firstYear || year > last)
          return { kind: 'year', message: `Zadejte rok ${String(firstYear)} až ${String(last)}.` };
        return this.takenYears().includes(year) ? { kind: 'year', message: 'Rok už je nastavený.' } : undefined;
      });
      for (const field of [path.incomeTaxRate, path.socialRate, path.socialBase, path.healthRate, path.healthBase]) {
        validate(field, ({ value }) =>
          parsePercent(value()) === undefined ? { kind: 'percent', message: percentMessage } : undefined,
        );
      }
    },
    {
      submission: {
        action: async (field) => {
          const setting = this.settingOf(field().value());
          const year = this.year() ?? Number(field().value().year);
          this.failed.set(undefined);
          try {
            await firstValueFrom(this.years.setShareTaxYear(this.accountId(), year, setting));
          } catch (error) {
            this.failed.set(messageOf(error));
            return undefined;
          }
          this.open.set(false);
          this.changed.emit();
          return undefined;
        },
      },
    },
  );

  /** The marginal rate of what the form holds; none while a field is invalid. */
  protected readonly total = computed(() => {
    const value = this.form().value();
    const parts = [value.incomeTaxRate, value.socialRate, value.socialBase, value.healthRate, value.healthBase];
    if (parts.some((part) => parsePercent(part) === undefined)) return undefined;
    return formatTaxRate(marginal(this.settingOf(value)));
  });

  constructor() {
    // Every opening starts from what the year has set, or from the defaults of a self-employed person.
    effect(() => {
      if (!this.open()) return;
      untracked(() => {
        const setting = this.setting();
        this.method.set(setting?.method ?? ShareTaxMethod.Business);
        this.aboveMaximum.set(setting?.aboveSocialMaximum ?? false);
        this.form().reset(this.formOf(setting, this.year()));
        this.failed.set(undefined);
      });
    });
  }

  protected chooseMethod(method: ShareTaxMethod): void {
    this.method.set(method);
    const defaults = this.defaults().find((setting) => setting.method === method);
    if (defaults === undefined) return;
    this.aboveMaximum.set(defaults.aboveSocialMaximum);
    this.form().value.set({ ...this.formOf(defaults, this.year()), year: this.form.year().value() });
  }

  protected close(open: boolean): void {
    if (!open && !this.form().submitting() && !this.deleting()) this.open.set(false);
  }

  protected async delete(year: number): Promise<void> {
    if (this.deleting()) return;
    this.deleting.set(true);
    this.failed.set(undefined);
    try {
      await firstValueFrom(this.years.deleteShareTaxYear(this.accountId(), year));
    } catch (error) {
      this.failed.set(messageOf(error));
      return;
    } finally {
      this.deleting.set(false);
    }
    this.open.set(false);
    this.changed.emit();
  }

  private formOf(setting: ShareTaxYearSetting | undefined, year: number | undefined): RateForm {
    const start = setting ?? this.defaults().find((item) => item.method === ShareTaxMethod.Business);
    return {
      year: year === undefined ? String(new Date().getFullYear()) : String(year),
      incomeTaxRate: text(start?.incomeTaxRate ?? 23),
      socialRate: text(start?.socialRate ?? 0),
      socialBase: text(start?.socialBase ?? 0),
      healthRate: text(start?.healthRate ?? 0),
      healthBase: text(start?.healthBase ?? 0),
    };
  }

  private settingOf(value: RateForm): ShareTaxYearSetting {
    const custom = this.custom();
    return {
      method: this.method(),
      incomeTaxRate: parsePercent(value.incomeTaxRate) ?? 0,
      socialRate: custom ? 0 : (parsePercent(value.socialRate) ?? 0),
      socialBase: custom ? 0 : (parsePercent(value.socialBase) ?? 0),
      healthRate: custom ? 0 : (parsePercent(value.healthRate) ?? 0),
      healthBase: custom ? 0 : (parsePercent(value.healthBase) ?? 0),
      aboveSocialMaximum: !custom && this.aboveMaximum(),
    };
  }
}

function messageOf(error: unknown): string {
  if (error instanceof HttpErrorResponse && error.status === 404) return 'Účet nebo rok už neexistuje.';
  if (error instanceof HttpErrorResponse && error.status === 400)
    return 'Server sazbu odmítl. Zkontrolujte rok a sazby.';
  return 'Spojení se serverem selhalo. Zkuste to znovu.';
}
