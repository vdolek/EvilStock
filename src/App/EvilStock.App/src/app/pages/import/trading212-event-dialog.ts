import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Trading212EventsService } from '../../api/generated';
import { CorporateEventKind, type Trading212EventItem, type Trading212EventSave } from '../../api/generated/model';
import { Alert } from '../../ui/alert/alert';
import { Button } from '../../ui/button/button';
import { Dialog } from '../../ui/dialog/dialog';
import { Field } from '../../ui/field/field';
import { formatDay, formatExactQuantity } from '../../ui/format';
import { Icon } from '../../ui/icon/icon';
import { InputFrame } from '../../ui/input-frame/input-frame';
import { Private } from '../../ui/private/private';
import { Segmented, type SegmentedOption } from '../../ui/segmented/segmented';
import { Select } from '../../ui/select/select';
import { Switch } from '../../ui/switch/switch';

const kinds: readonly SegmentedOption<CorporateEventKind>[] = [
  { value: CorporateEventKind.SpinOff, label: 'Spin‑off' },
  { value: CorporateEventKind.Merger, label: 'Fúze' },
];

/** A number with a decimal comma or point, or undefined. */
function parse(text: string): number | undefined {
  const number = text.replace(/\s/g, '').replace(',', '.');
  return /^\d+(?:\.\d+)?$/.test(number) ? Number(number) : undefined;
}

function written(value: number | null | undefined): string {
  return value == null ? '' : String(value).replace('.', ',');
}

/** Enters a spin-off or a merger, or changes an entered one. */
@Component({
  selector: 'app-trading212-event-dialog',
  imports: [Alert, Button, Dialog, Field, Icon, InputFrame, Private, Segmented, Select, Switch],
  templateUrl: './trading212-event-dialog.html',
  styleUrl: './trading212-event-dialog.css',
})
export class Trading212EventDialog {
  private readonly events = inject(Trading212EventsService);

  readonly item = input.required<Trading212EventItem>();
  readonly saved = output();
  readonly dismissed = output();

  protected readonly kinds = kinds;
  protected readonly kind = linkedSignal(() => this.item().entry.kind);
  protected readonly merger = computed(() => this.kind() === CorporateEventKind.Merger);
  protected readonly from = linkedSignal(() => this.item().entry.fromAssetId ?? '');
  protected readonly to = linkedSignal(() => this.item().entry.toTitle ?? '');
  protected readonly fromQuantity = linkedSignal(() => written(this.item().entry.fromQuantity));
  protected readonly toQuantity = linkedSignal(() => written(this.item().entry.toQuantity));
  protected readonly percent = linkedSignal(() => written(this.item().entry.costPercent));
  protected readonly cash = linkedSignal(() => written(this.item().entry.cash));
  protected readonly keeps = linkedSignal(() => this.item().entry.keepsAcquisitionDay);

  protected readonly busy = signal(false);
  protected readonly failure = signal<string | undefined>(undefined);
  /** Errors show after the first attempt to save. */
  private readonly attempted = signal(false);

  protected readonly subtitle = computed(
    () => `Trading 212 · ${this.item().accountName} · ${formatDay(this.item().day)}`,
  );
  protected readonly held = computed(() => this.item().heldTitles.find((title) => title.assetId === this.from()));
  protected readonly heldHint = computed(() => {
    const held = this.held();
    return held ? `V držení ${formatExactQuantity(held.quantity)} ks` : undefined;
  });
  private readonly toSymbol = computed(() => this.item().newTitles.find((title) => title.value === this.to())?.symbol);

  protected readonly errors = computed(() => {
    const shown = this.attempted();
    const held = this.held();
    const removed = parse(this.fromQuantity());
    const share = parse(this.percent());
    const error = (wrong: boolean, message: string) => (shown && wrong ? message : undefined);

    return {
      from: error(!held, 'Vyberte titul v držení.'),
      to: error(!this.to(), 'Vyberte nový titul.'),
      toQuantity: error(!parse(this.toQuantity()), 'Zadejte kladný počet kusů.'),
      fromQuantity: error(
        this.merger() && (!removed || (held !== undefined && removed > held.quantity)),
        'Zadejte počet kusů nejvýš v držení.',
      ),
      percent: error(!this.merger() && !(share && share < 100), 'Zadejte podíl mezi 0 a 100 %.'),
      cash: error(this.merger() && this.cash().trim() !== '' && parse(this.cash()) === undefined, 'Zadejte částku.'),
    };
  });

  protected readonly shares = computed(() => {
    const share = parse(this.percent());
    const held = this.held();
    const symbol = this.toSymbol();
    if (!held || !symbol || !share || share >= 100) return undefined;
    const rest = formatExactQuantity(Math.round((100 - share) * 1e6) / 1e6);
    return `${held.symbol} zůstane ${rest} % pořizovací ceny, ${symbol} dostane ${formatExactQuantity(share)} %.`;
  });

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    this.attempted.set(true);
    this.failure.set(undefined);
    if (Object.values(this.errors()).some(Boolean)) return;

    this.busy.set(true);
    const item = this.item();
    try {
      await firstValueFrom(
        item.id
          ? this.events.updateTrading212Event(item.id, this.entry())
          : this.events.createTrading212Event(this.entry()),
      );
      this.saved.emit();
    } catch (error) {
      this.failure.set(reason(error));
    }
    this.busy.set(false);
  }

  private entry(): Trading212EventSave {
    const merger = this.merger();
    return {
      sourceKeys: this.item().entry.sourceKeys,
      kind: this.kind(),
      fromAssetId: this.from(),
      toTitle: this.to(),
      fromQuantity: merger ? parse(this.fromQuantity()) : null,
      toQuantity: parse(this.toQuantity()),
      costPercent: merger ? null : parse(this.percent()),
      cash: merger ? (parse(this.cash()) ?? null) : null,
      keepsAcquisitionDay: this.keeps(),
    };
  }
}

function reason(error: unknown): string {
  const status = error instanceof HttpErrorResponse ? error.status : 0;
  if (status === 409) return 'Právě běží stažení z Trading 212, zkuste to po něm.';
  if (status === 404) return 'Událost už neexistuje, načtěte stránku znovu.';
  return status === 400 ? 'Zápis byl odmítnut, zkontrolujte zadané hodnoty.' : 'Zápis se nepodařilo uložit.';
}
