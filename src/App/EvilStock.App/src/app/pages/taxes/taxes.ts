import { DOCUMENT, NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { TaxReportService, getTaxReportResource } from '../../api/generated';
import type { GetTaxReportParams, TaxFilingItem, TaxReportItem, TaxSectionItem } from '../../api/generated/model';
import { TaxExportFormat, TaxRateKind } from '../../api/generated/model';
import { analysisDefinition } from '../../shell/navigation';
import { Alert } from '../../ui/alert/alert';
import { BusyOverlay } from '../../ui/busy-overlay/busy-overlay';
import { Button } from '../../ui/button/button';
import { Card } from '../../ui/card/card';
import { CopyValue } from '../../ui/copy-value/copy-value';
import { DataList } from '../../ui/data-list/data-list';
import { formatMoney, formatShare } from '../../ui/format';
import { Help } from '../../ui/help/help';
import type { IconName } from '../../ui/icon/icons';
import { LimitMeter } from '../../ui/limit-meter/limit-meter';
import { PageHeader } from '../../ui/page-header/page-header';
import { Popover } from '../../ui/popover/popover';
import { amountScale, scaled } from '../../ui/private/amount-scale';
import { PrivateMode } from '../../ui/private/private-mode';
import { Private } from '../../ui/private/private';
import { Segmented, SegmentedOption } from '../../ui/segmented/segmented';
import { Select } from '../../ui/select/select';
import { Sheet } from '../../ui/sheet/sheet';
import { Spinner } from '../../ui/spinner/spinner';
import { StatTile } from '../../ui/stat-tile/stat-tile';
import { TaxOutlook } from './tax-outlook';
import { TaxRewards } from './tax-rewards';
import { TaxSales } from './tax-sales';
import { TaxShares } from './tax-shares';
import { TaxTotal } from './tax-total';
import { filingPlace, filingTexts, warningGroups } from './tax-texts';
import { queryParam, updateQuery } from '../../investments/query-params';

export const taxRates = [23, 15] as const;

const exportFormats: { format: TaxExportFormat; label: string; icon: IconName; suffix: string }[] = [
  { format: TaxExportFormat.FullPdf, label: 'Plný přehled', icon: 'file-type-pdf', suffix: '-plny.pdf' },
  { format: TaxExportFormat.OfficePdf, label: 'Pro úřad', icon: 'file-certificate', suffix: '-pro-urad.pdf' },
  { format: TaxExportFormat.Xlsx, label: 'Excel', icon: 'file-spreadsheet', suffix: '.xlsx' },
  { format: TaxExportFormat.Csv, label: 'CSV', icon: 'download', suffix: '.csv' },
];

/** The report the address asks for; the server chooses what it leaves out. */
function readParams(params: ParamMap): GetTaxReportParams {
  const year = Number(params.get('year'));
  const taxRate = Number(params.get('taxRate'));
  return {
    ...(Number.isInteger(year) && year > 0 ? { year } : {}),
    ...(taxRates.some((known) => known === taxRate) ? { taxRate } : {}),
  };
}

export const taxesHelp = {
  rate: 'Jednotný kurz je průměr kurzů ČNB k poslednímu dni každého měsíce roku a platí pro celé přiznání: všechny příjmy a výdaje v cizí měně za rok. Denní kurz je kurz ČNB dne události. Výhodnější je kurz s nižším odhadem daně a pojistného celkem (§ 7, § 8 a § 10). Zvolený kurz si aplikace pro rok zapamatuje a použije ho i pro nabývací cenu akcií přidělených v tom roce.',
};

/** The tax report of a year: the sales, the foreign dividends and interest, the share grants and the rows of the return. */
@Component({
  selector: 'app-taxes',
  imports: [
    Alert,
    BusyOverlay,
    Button,
    Card,
    CopyValue,
    DataList,
    Help,
    LimitMeter,
    NgTemplateOutlet,
    PageHeader,
    Popover,
    Private,
    RouterLink,
    Segmented,
    Select,
    Sheet,
    Spinner,
    StatTile,
    TaxOutlook,
    TaxRewards,
    TaxSales,
    TaxShares,
    TaxTotal,
  ],
  templateUrl: './taxes.html',
  styleUrls: ['../page.css', './taxes.css'],
})
export class Taxes {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly reports = inject(TaxReportService);
  private readonly document = inject(DOCUMENT);
  private readonly privateMode = inject(PrivateMode);

  protected readonly definition = analysisDefinition('/taxes');
  protected readonly help = taxesHelp;
  protected readonly taxRates = taxRates;

  protected readonly params = queryParam(this.route, readParams);
  protected readonly report = getTaxReportResource(this.params);
  /** The report shown; the last one stays while the next one loads. */
  protected readonly data = linkedSignal<
    { value?: TaxReportItem; loading: boolean; failed: boolean },
    TaxReportItem | undefined
  >({
    source: () => ({
      value: this.report.hasValue() ? this.report.value() : undefined,
      loading: this.report.isLoading(),
      failed: this.report.error() !== undefined,
    }),
    computation: (source, previous) => (source.loading || source.failed ? previous?.value : source.value),
  });

  protected readonly rateOptions = computed<SegmentedOption<TaxRateKind>[]>(() =>
    (this.data()?.rateOptions ?? [])
      .filter((option) => option.available)
      .map((option) => ({
        value: option.kind,
        label: option.kind === TaxRateKind.Daily ? 'Denní kurz ČNB' : 'Jednotný kurz',
        shortLabel: option.kind === TaxRateKind.Daily ? 'Denní ČNB' : 'Jednotný',
        ...(option.better && this.data()?.rateOptions.filter((other) => other.available).length === 2
          ? { icon: 'thumb-up' as const }
          : {}),
      })),
  );
  protected readonly rateComparison = computed(() =>
    (this.data()?.rateOptions ?? [])
      .map((option) =>
        option.available
          ? `${option.kind === TaxRateKind.Daily ? 'denní kurz' : 'jednotný kurz'}${option.provisional ? ' (předběžný)' : ''} ${formatMoney(option.estimate)}${option.better ? ' (výhodnější)' : ''}`
          : 'jednotný kurz rok nemá',
      )
      .join(' · '),
  );
  /** The rate and the tax rate on the phone's button of the calculation. */
  protected readonly calcLabel = computed(() => {
    const data = this.data();
    if (!data) return '';
    const rate = this.rateOptions().find((option) => option.value === data.rate);
    return `${rate?.shortLabel ?? rate?.label ?? ''} · ${String(data.taxRate)}\u00a0%`;
  });
  protected readonly calcOpen = signal(false);
  protected readonly exportMenuOpen = signal(false);
  protected readonly exportSheetOpen = signal(false);
  protected readonly warnings = computed(() => warningGroups(this.data()?.warnings ?? []));
  protected readonly subtitle = computed(() => {
    const data = this.data();
    if (!data) return 'Podklad k přiznání';
    return `Podklad k přiznání za rok ${String(data.year)}${data.yearOpen ? ' · rok ještě neskončil, čísla se mohou změnit' : ''}`;
  });

  protected readonly savingRate = signal(false);
  protected readonly rateFailed = signal(false);

  protected readonly exportFormats = exportFormats;
  protected readonly exporting = signal<TaxExportFormat | null>(null);
  protected readonly exportFailed = signal(false);

  protected readonly formatMoney = formatMoney;
  protected readonly formatShare = formatShare;
  protected readonly filingPlace = filingPlace;
  protected readonly filingTexts = filingTexts;

  protected chooseYear(year: string): void {
    this.update({ year });
  }

  /** Leaves the year to the server, which takes the current one. */
  protected currentYear(): void {
    this.update({ year: null });
  }

  /** Remembers the rate kind of the year shown, the preselected one too, and calculates the report again. */
  protected async chooseRate(kind: TaxRateKind): Promise<void> {
    const data = this.data();
    if (!data || this.savingRate()) return;
    this.savingRate.set(true);
    this.rateFailed.set(false);
    try {
      await firstValueFrom(this.reports.chooseTaxRate(data.year, { kind }));
      this.report.reload();
    } catch {
      this.rateFailed.set(true);
    } finally {
      this.savingRate.set(false);
    }
  }

  protected chooseTaxRate(taxRate: string): void {
    this.update({ taxRate });
  }

  /** Downloads the report shown, at its year, rate and tax rate, as a file of the format. */
  protected async export(item: (typeof exportFormats)[number]): Promise<void> {
    const format = item.format;
    const data = this.data();
    if (!data || this.exporting()) return;
    this.exporting.set(format);
    this.exportFailed.set(false);
    try {
      const file = await firstValueFrom(
        this.reports.exportTaxReport({ year: data.year, rate: data.rate, taxRate: data.taxRate, format }),
      );
      const link = this.document.createElement('a');
      link.href = URL.createObjectURL(file);
      link.download = `dane-${String(data.year)}${item.suffix}`;
      this.document.body.append(link);
      link.click();
      link.remove();
      // A URL revoked in the same task can cancel the download.
      setTimeout(() => {
        URL.revokeObjectURL(link.href);
      });
    } catch {
      this.exportFailed.set(true);
    } finally {
      this.exporting.set(null);
      this.exportMenuOpen.set(false);
      this.exportSheetOpen.set(false);
    }
  }

  /** The value of a row as the return takes it: whole crowns without spaces. */
  protected filingValue(row: TaxFilingItem): string {
    return String(Math.round(row.value));
  }

  /**
   * Whether the limit exempts every sale; a sale outside the limit stays taxable within it. The limit is judged from
   * the amount as it shows, so the sample amounts tell nothing.
   */
  protected exemptByLimit(section: TaxSectionItem): boolean {
    const within =
      amountScale() === 1 || section.limit == null ? section.withinLimit : scaled(section.limitIncome) <= section.limit;
    return within && section.taxableIncome === 0;
  }

  /** The tone of the section's tile; none while the amounts are blurred. */
  protected sectionTone(section: TaxSectionItem): string {
    if (this.privateMode.mode() === 'blur') return '';
    return this.exemptByLimit(section) ? 'tone-gain' : 'tone-warning';
  }

  /** The section's line in its tile: whether the limit exempted it, or how much is taxed; blurred, only what it shows. */
  protected sectionState(section: TaxSectionItem): string {
    if (section.income === 0) return 'žádné prodeje';
    if (this.privateMode.mode() === 'blur') return 'daň ze základu';
    if (this.exemptByLimit(section)) return 'vše osvobozeno limitem, do přiznání nic';
    if (section.base > 0) return `daň ${String(this.data()?.taxRate ?? '')} % ze základu`;
    // A taxable sale goes into the return even where its expenses leave nothing to tax.
    if (section.taxableIncome > 0) {
      return `základ nula${section.unclaimedLoss > 0 ? ' kvůli ztrátě' : ''}, prodeje do přiznání patří`;
    }
    return 'základ nula, do přiznání nic';
  }

  private update(queryParams: Record<string, string | null>): void {
    void updateQuery(this.router, this.route, queryParams);
  }
}
