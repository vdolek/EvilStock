import { Component, computed, effect, inject, signal } from '@angular/core';
import { form, FormField, FormRoot, validate } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { SettingsService, getSettingsResource } from '../../api/generated';
import type { KindAssumptionItem, ProjectionAssumptionsItem } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { Columns } from '../../ui/columns/columns';
import { Field } from '../../ui/field/field';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { PageHeader } from '../../ui/page-header/page-header';
import { Spinner } from '../../ui/spinner/spinner';
import { kindNames } from '../allocation/parts';

type KindKey = 'fund' | 'stock' | 'crypto' | 'currency';

interface KindText {
  annualReturn: string;
  annualVolatility: string;
}

type AssumptionsForm = Record<KindKey, KindText> & { priorMonths: string };

const kinds: readonly { key: KindKey; name: string }[] = [
  { key: 'fund', name: kindNames.Fund },
  { key: 'stock', name: kindNames.Stock },
  { key: 'crypto', name: kindNames.Crypto },
  { key: 'currency', name: kindNames.Currency },
];

/** The limits of the API, in percent and months. */
export const limits = { minReturn: -50, maxReturn: 50, maxVolatility: 200, minMonths: 1, maxMonths: 600 };

/** A percentage typed with a decimal comma or point and at most two decimals within the bounds, or undefined. */
export function parsePercent(text: string, min: number, max: number): number | undefined {
  const value = text.replace(/\s/g, '').replace(',', '.').replace('−', '-');
  if (!/^-?\d+(?:\.\d{1,2})?$/.test(value)) return undefined;
  const percent = Number(value);
  return percent >= min && percent <= max ? percent : undefined;
}

/** A whole number of months within the bounds, or undefined. */
export function parseMonths(text: string): number | undefined {
  const value = text.replace(/\s/g, '');
  if (!/^\d+$/.test(value)) return undefined;
  const months = Number(value);
  return months >= limits.minMonths && months <= limits.maxMonths ? months : undefined;
}

function percentText(fraction: number): string {
  return String(Math.round(fraction * 10000) / 100).replace('.', ',');
}

function toForm(item: ProjectionAssumptionsItem): AssumptionsForm {
  const kind = (assumption: KindAssumptionItem): KindText => ({
    annualReturn: percentText(assumption.annualReturn),
    annualVolatility: percentText(assumption.annualVolatility),
  });
  return {
    fund: kind(item.fund),
    stock: kind(item.stock),
    crypto: kind(item.crypto),
    currency: kind(item.currency),
    priorMonths: String(item.priorMonths),
  };
}

function toItem(value: AssumptionsForm): ProjectionAssumptionsItem {
  const kind = (text: KindText): KindAssumptionItem => ({
    annualReturn: (parsePercent(text.annualReturn, limits.minReturn, limits.maxReturn) ?? 0) / 100,
    annualVolatility: (parsePercent(text.annualVolatility, 0, limits.maxVolatility) ?? 0) / 100,
  });
  return {
    fund: kind(value.fund),
    stock: kind(value.stock),
    crypto: kind(value.crypto),
    currency: kind(value.currency),
    priorMonths: parseMonths(value.priorMonths) ?? 0,
  };
}

const empty: AssumptionsForm = {
  fund: { annualReturn: '', annualVolatility: '' },
  stock: { annualReturn: '', annualVolatility: '' },
  crypto: { annualReturn: '', annualVolatility: '' },
  currency: { annualReturn: '', annualVolatility: '' },
  priorMonths: '',
};

type Notice = 'saved' | 'reset' | 'failed';

@Component({
  selector: 'app-projection-assumptions',
  imports: [Alert, Button, Card, Columns, Field, FormField, FormRoot, InputFrame, PageHeader, Spinner],
  templateUrl: './projection-assumptions.html',
  styleUrls: ['../page.css', './projection-assumptions.css'],
})
export class ProjectionAssumptions {
  private readonly settings = inject(SettingsService);

  protected readonly kinds = kinds;
  protected readonly loaded = getSettingsResource();
  protected readonly defaults = computed(() =>
    this.loaded.hasValue() ? toForm(this.loaded.value().projectionDefault) : undefined,
  );
  protected readonly notice = signal<Notice | undefined>(undefined);
  protected readonly resetting = signal(false);

  private readonly model = signal<AssumptionsForm>(empty);

  protected readonly form = form(
    this.model,
    (path) => {
      for (const { key } of kinds) {
        validate(path[key].annualReturn, ({ value }) =>
          parsePercent(value(), limits.minReturn, limits.maxReturn) === undefined
            ? {
                kind: 'return',
                message: `Zadejte číslo od ${String(limits.minReturn)} do ${String(limits.maxReturn)}.`,
              }
            : undefined,
        );
        validate(path[key].annualVolatility, ({ value }) =>
          parsePercent(value(), 0, limits.maxVolatility) === undefined
            ? { kind: 'volatility', message: `Zadejte číslo od 0 do ${String(limits.maxVolatility)}.` }
            : undefined,
        );
      }
      validate(path.priorMonths, ({ value }) =>
        parseMonths(value()) === undefined
          ? {
              kind: 'months',
              message: `Zadejte celý počet měsíců od ${String(limits.minMonths)} do ${String(limits.maxMonths)}.`,
            }
          : undefined,
      );
    },
    {
      submission: {
        action: async (field) => {
          this.notice.set(undefined);
          try {
            await firstValueFrom(this.settings.saveProjection(toItem(field().value())));
            this.notice.set('saved');
          } catch {
            this.notice.set('failed');
          }
          return undefined;
        },
      },
    },
  );

  /** The share of ten years of history against the typed months, or undefined while they are not valid. */
  protected readonly tenYearsWeight = computed(() => {
    const months = parseMonths(this.model().priorMonths);
    return months === undefined ? undefined : Math.round((120 / (120 + months)) * 100);
  });

  constructor() {
    effect(() => {
      if (this.loaded.hasValue()) this.form().reset(toForm(this.loaded.value().projection));
    });
  }

  protected async reset(): Promise<void> {
    const defaults = this.defaults();
    if (this.resetting() || !defaults) return;
    this.notice.set(undefined);
    this.resetting.set(true);
    try {
      await firstValueFrom(this.settings.resetProjection());
      this.form().reset(defaults);
      this.notice.set('reset');
    } catch {
      this.notice.set('failed');
    } finally {
      this.resetting.set(false);
    }
  }
}
